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

        public MessagesController(MessageService messageService, UserService userService)
        {
            _messageService = messageService;
            _userService = userService;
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
                var (items, next) = await _messageService.HistoryAsync(conversationId, limit, cursor);

                return new MessagePageDto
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
                    NextCursor = next
                };
            }
            catch (FormatException)
            {
                return BadRequest(new { message = "Malformed cursor" });
            }
        }
    }
}