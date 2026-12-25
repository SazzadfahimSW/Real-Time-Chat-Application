using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UserRegistration.Dtos;
using UserRegistration.Models;
using UserRegistration.Services;

namespace UserRegistration.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class ConversationsController : ControllerBase
    {
        private static readonly Dictionary<string, Message> NoMessages = new();
        private static readonly Dictionary<string, long> NoCounts = new();

        private readonly ConversationService _conversations;
        private readonly MessageService _messages;
        private readonly UnreadService _unread;
        private readonly UserService _users;

        public ConversationsController(
            ConversationService conversations,
            MessageService messages,
            UnreadService unread,
            UserService users)
        {
            _conversations = conversations;
            _messages = messages;
            _unread = unread;
            _users = users;
        }

        [HttpGet]
        public async Task<ActionResult<List<ConversationDto>>> List()
        {
            var me = User.Identity?.Name;

            if (string.IsNullOrEmpty(me)) return Unauthorized();

            var conversations = await _conversations.ForUserAsync(me);
            var ids = conversations.Select(x => x.Id!).ToList();

            var latest = (await _messages.LatestPerConversationAsync(ids))
                .ToDictionary(message => message.ConversationId);

            var unread = await _unread.CountsAsync(me);

            return conversations
                .Select(conversation => Map(conversation, me, latest, unread))
                .OrderByDescending(dto => dto.SentAt ?? DateTime.MinValue)
                .ToList();
        }

        [HttpPost("direct/{withUser}")]
        public async Task<ActionResult<ConversationDto>> Direct(string withUser)
        {
            var me = User.Identity?.Name;

            if (string.IsNullOrEmpty(me)) return Unauthorized();

            var other = await _users.FindByUserNameAsync(withUser);

            if (other is null) return NotFound();

            var conversation = await _conversations.GetOrCreateDirectAsync(me, other.UserName!);

            return Map(conversation, me, NoMessages, NoCounts);
        }

        [HttpPost("group")]
        public async Task<ActionResult<ConversationDto>> Group([FromBody] CreateGroupRequest request)
        {
            var me = User.Identity?.Name;

            if (string.IsNullOrEmpty(me)) return Unauthorized();

            var resolved = new List<string>();

            foreach (var member in request.Members.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                var user = await _users.FindByUserNameAsync(member);

                if (user is null) return BadRequest(new { message = $"No such user: {member}" });

                resolved.Add(user.UserName!);
            }

            var conversation = await _conversations.CreateGroupAsync(request.Name, resolved, me);

            return Map(conversation, me, NoMessages, NoCounts);
        }

        [HttpPost("{id}/members/{userName}")]
        public async Task<IActionResult> AddMember(string id, string userName)
        {
            var me = User.Identity?.Name;

            if (string.IsNullOrEmpty(me)) return Unauthorized();

            if (await _conversations.GetIfMemberAsync(id, me) is null) return NotFound();

            var user = await _users.FindByUserNameAsync(userName);

            if (user is null) return NotFound();

            await _conversations.AddMemberAsync(id, user.UserName!);

            return NoContent();
        }

        [HttpDelete("{id}/members/{userName}")]
        public async Task<IActionResult> RemoveMember(string id, string userName)
        {
            var me = User.Identity?.Name;

            if (string.IsNullOrEmpty(me)) return Unauthorized();

            var conversation = await _conversations.GetIfMemberAsync(id, me);

            if (conversation is null) return NotFound();

            var leavingSelf = string.Equals(userName, me, StringComparison.OrdinalIgnoreCase);

            if (!leavingSelf
                && !string.Equals(conversation.CreatedBy, me, StringComparison.OrdinalIgnoreCase))
            {
                return Forbid();
            }

            await _conversations.RemoveMemberAsync(id, userName);

            return NoContent();
        }
        [HttpPost("{id}/invite")]
        public async Task<ActionResult<InviteDto>> CreateInvite(string id)
        {
            var me = User.Identity?.Name;

            if (string.IsNullOrEmpty(me)) return Unauthorized();

            if (await _conversations.GetIfMemberAsync(id, me) is null) return NotFound();

            var conversation = await _conversations.EnsureInviteAsync(id);

            if (conversation?.InviteToken is null)
                return BadRequest(new { message = "Only groups can have invite links." });

            return new InviteDto
            {
                Token = conversation.InviteToken,
                CreatedAt = conversation.InviteCreatedAt ?? DateTime.UtcNow
            };
        }

        [HttpDelete("{id}/invite")]
        public async Task<IActionResult> RevokeInvite(string id)
        {
            var me = User.Identity?.Name;

            if (string.IsNullOrEmpty(me)) return Unauthorized();

            var conversation = await _conversations.GetIfMemberAsync(id, me);

            if (conversation is null) return NotFound();

            if (!string.Equals(conversation.CreatedBy, me, StringComparison.OrdinalIgnoreCase))
                return Forbid();

            await _conversations.RevokeInviteAsync(id);

            return NoContent();
        }

        [HttpGet("invite/{token}")]
        public async Task<ActionResult<InvitePreviewDto>> Preview(string token)
        {
            var me = User.Identity?.Name;

            if (string.IsNullOrEmpty(me)) return Unauthorized();

            var conversation = await _conversations.ByInviteTokenAsync(token);

            if (conversation is null) return NotFound();

            return new InvitePreviewDto
            {
                Id = conversation.Id!,
                Name = conversation.Name ?? "Group",
                MemberCount = conversation.Members.Count,
                AlreadyMember = conversation.Members.Contains(me.ToLowerInvariant())
            };
        }

        [HttpPost("invite/{token}/join")]
        public async Task<ActionResult<ConversationDto>> Join(string token)
        {
            var me = User.Identity?.Name;

            if (string.IsNullOrEmpty(me)) return Unauthorized();

            var conversation = await _conversations.JoinByInviteAsync(token, me);

            if (conversation is null) return NotFound();

            return Map(conversation, me, NoMessages, NoCounts);
        }

        private static ConversationDto Map(
            Conversation conversation,
            string me,
            IReadOnlyDictionary<string, Message> latest,
            IReadOnlyDictionary<string, long> unread)
        {
            var title = conversation.Kind == ConversationKind.Group
                ? conversation.Name ?? "Group"
                : conversation.Members
                    .FirstOrDefault(member =>
                        !string.Equals(member, me, StringComparison.OrdinalIgnoreCase))
                  ?? me;

            latest.TryGetValue(conversation.Id!, out var last);

            return new ConversationDto
            {
                Id = conversation.Id!,
                Kind = conversation.Kind,
                Title = title,
                Members = conversation.Members,
                LastMessage = last?.Text ?? string.Empty,
                LastFrom = last?.From ?? string.Empty,
                LastFromMe = last is not null
                    && string.Equals(last.From, me, StringComparison.OrdinalIgnoreCase),
                SentAt = last?.SentAt,
                Unread = unread.GetValueOrDefault(conversation.Id!),
                CreatedBy = conversation.CreatedBy,
            };
        }
    }
}