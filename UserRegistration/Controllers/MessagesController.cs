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
        private readonly ConversationService _conversations;

        public MessagesController(MessageService messageService, ConversationService conversations)
        {
            _messageService = messageService;
            _conversations = conversations;
        }

        [HttpGet("since")]
        public async Task<ActionResult<MessagePageDto>> Since(
            [FromQuery] string? cursor = null,
            [FromQuery] int limit = MessageService.DefaultPageSize)
        {
            var me = User.Identity?.Name;

            if (string.IsNullOrEmpty(me)) return Unauthorized();

            var ids = (await _conversations.ForUserAsync(me)).Select(x => x.Id!).ToList();

            try
            {
                var (items, next, hasMore) = await _messageService.SinceAsync(ids, limit, cursor);

                return Page(items, next, hasMore);
            }
            catch (FormatException)
            {
                return BadRequest(new { message = "Malformed cursor" });
            }
        }

        [HttpGet("{conversationId}")]
        public async Task<ActionResult<MessagePageDto>> History(
            string conversationId,
            [FromQuery] int limit = MessageService.DefaultPageSize,
            [FromQuery] string? cursor = null)
        {
            var me = User.Identity?.Name;

            if (string.IsNullOrEmpty(me)) return Unauthorized();

            if (await _conversations.GetIfMemberAsync(conversationId, me) is null)
                return NotFound();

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
            ConversationId = x.ConversationId,
            From = x.From,
            Text = x.Text,
            SentAt = x.SentAt,
            ClientMessageId = x.ClientMessageId,
            Attachment = x.Attachment is null ? null : new AttachmentDto
            {
                Key = x.Attachment.Key,
                FileName = x.Attachment.FileName,
                ContentType = x.Attachment.ContentType,
                Size = x.Attachment.Size,
                IsImage = StorageService.IsImage(x.Attachment.ContentType)
            }
        }).ToList(),
        NextCursor = next,
        HasMore = hasMore
    };

    }
}