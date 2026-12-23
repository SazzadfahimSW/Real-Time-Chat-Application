using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UserRegistration.Dtos;
using UserRegistration.Services;

namespace UserRegistration.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class MessagesController : ControllerBase
    {
        private readonly MessageService _messageService;
        private readonly UserService _userService;
        private readonly UnreadService _unreadService;

        public MessagesController(
            MessageService messageService, UserService userService, UnreadService unreadService)
        {
            _messageService = messageService;
            _userService = userService;
            _unreadService = unreadService;
        }

        [HttpGet("conversations")]
        public async Task<ActionResult<List<ConversationDto>>> Conversations(
            [FromQuery] int limit = MessageService.DefaultPageSize)
        {
            var me = User.Identity?.Name;

            if (string.IsNullOrEmpty(me)) return Unauthorized();

            var summaries = await _messageService.ConversationsAsync(me, limit);
            var unread = await _unreadService.CountsAsync(me);

            return summaries.Select(summary =>
            {
                var mine = string.Equals(summary.From, me, StringComparison.OrdinalIgnoreCase);

                return new ConversationDto
                {
                    UserName = mine ? summary.To : summary.From,
                    LastMessage = summary.Text,
                    LastFromMe = mine,
                    SentAt = summary.SentAt,
                    Unread = unread.GetValueOrDefault(summary.ConversationId)
                };
            }).ToList();
        }

        [HttpGet("since")]
        public async Task<ActionResult<MessagePageDto>> Since(
            [FromQuery] string? cursor = null,
            [FromQuery] int limit = MessageService.DefaultPageSize)
        {
            var me = User.Identity?.Name;

            if (string.IsNullOrEmpty(me)) return Unauthorized();

            try
            {
                var (items, next, hasMore) = await _messageService.SinceAsync(me, limit, cursor);

                return Page(items, next, hasMore);
            }
            catch (FormatException)
            {
                return BadRequest(new { message = "Malformed cursor" });
            }
        }

        [HttpGet("{withUser}")]
        public async Task<ActionResult<MessagePageDto>> History(
            string withUser,
            [FromQuery] int limit = MessageService.DefaultPageSize,
            [FromQuery] string? cursor = null)
        {
            var me = User.Identity?.Name;

            if (string.IsNullOrEmpty(me)) return Unauthorized();

            if (await _userService.FindByUserNameAsync(withUser) is null)
                return NotFound();

            var conversationId = MessageService.ConversationIdFor(me, withUser);

            try
            {
                var (items, next, hasMore) =
                    await _messageService.HistoryAsync(conversationId, limit, cursor);

                return Page(items, next, hasMore);
            }
            catch (FormatException)
            {
                return BadRequest(new { message = "Malformed cursor" });
            }
        }

        private static MessagePageDto Page(
            List<Models.Message> items, string? next, bool hasMore) =>
            new()
            {
                Items = items.Select(x => new MessageDto
                {
                    Id = x.Id,
                    From = x.From,
                    To = x.To,
                    Text = x.Text,
                    SentAt = x.SentAt,
                    ClientMessageId = x.ClientMessageId
                }).ToList(),
                NextCursor = next,
                HasMore = hasMore
            };
    }
}