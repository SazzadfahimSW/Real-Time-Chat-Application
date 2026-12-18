using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UserRegistration.Dtos;
using UserRegistration.Services;

namespace UserRegistration.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class OnlineUsersController(RedisCacheService redisService) : ControllerBase
    {
        private readonly RedisCacheService _redisService = redisService;

        [HttpGet]
        public async Task<ActionResult<List<UserResponseDto>>> GetOnlineUsers() =>
            await _redisService.OnlineUsersAsync();
    }
}