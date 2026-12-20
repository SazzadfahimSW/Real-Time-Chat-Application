using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UserRegistration.Services;

namespace UserRegistration.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class UnreadController : ControllerBase
    {
        private readonly UnreadService _unread;

        public UnreadController(UnreadService unread)
        {
            _unread = unread;
        }

        [HttpGet]
        public async Task<ActionResult<Dictionary<string, long>>> Counts()
        {
            var me = User.Identity?.Name;

            if (string.IsNullOrEmpty(me)) return Unauthorized();

            return await _unread.CountsAsync(me);
        }

        [HttpDelete("{withUser}")]
        public async Task<IActionResult> Clear(string withUser)
        {
            var me = User.Identity?.Name;

            if (string.IsNullOrEmpty(me)) return Unauthorized();

            await _unread.ClearAsync(me, MessageService.ConversationIdFor(me, withUser));

            return NoContent();
        }
    }
}