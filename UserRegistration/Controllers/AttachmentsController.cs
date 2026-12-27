using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UserRegistration.Dtos;
using UserRegistration.Services;

namespace UserRegistration.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class AttachmentsController : ControllerBase
    {
        private readonly StorageService _storage;
        private readonly ConversationService _conversations;
        private readonly MessageService _messages;

        public AttachmentsController(
            StorageService storage,
            ConversationService conversations,
            MessageService messages)
        {
            _storage = storage;
            _conversations = conversations;
            _messages = messages;
        }

        [HttpPost("ticket")]
        public async Task<ActionResult<UploadTicketResponse>> Ticket(
            [FromBody] UploadTicketRequest request)
        {
            var me = User.Identity?.Name;

            if (string.IsNullOrEmpty(me)) return Unauthorized();

            if (!_storage.IsConfigured)
                return StatusCode(StatusCodes.Status503ServiceUnavailable,
                    new { message = "Attachments are unavailable right now." });

            if (await _conversations.GetIfMemberAsync(request.ConversationId, me) is null)
                return NotFound();

            if (!StorageService.IsAllowed(request.ContentType))
                return BadRequest(new { message = "That file type is not allowed." });

            if (request.Size > _storage.MaxBytes)
                return BadRequest(new { message = $"Files must be under {_storage.MaxBytes / (1024 * 1024)} MB." });

            var key = StorageService.KeyFor(request.ConversationId, request.FileName);
            var (url, expires) = _storage.PresignPut(key, request.ContentType);

            return new UploadTicketResponse
            {
                Key = key,
                UploadUrl = url,
                ContentType = request.ContentType,
                ExpiresAt = expires
            };
        }

        [HttpGet("link/{*key}")]
        public async Task<ActionResult<object>> Link(string key)
        {
            var me = User.Identity?.Name;

            if (string.IsNullOrEmpty(me)) return Unauthorized();

            if (!_storage.IsConfigured)
                return StatusCode(StatusCodes.Status503ServiceUnavailable,
                    new { message = "Attachments are unavailable right now." });

            var conversationId = StorageService.ConversationOf(key);

            if (conversationId.Length == 0) return NotFound();

            if (await _conversations.GetIfMemberAsync(conversationId, me) is null)
                return NotFound();

            var message = await _messages.FindByAttachmentKeyAsync(key);

            if (message is null) return NotFound();

            return new
            {
                url = _storage.PresignGet(key, message.Attachment!.FileName, message.Attachment.ContentType)
            };
        }
    }
}