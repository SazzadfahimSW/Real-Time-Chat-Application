using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UserRegistration.Dtos;
using UserRegistration.Helpers;
using UserRegistration.Models;
using UserRegistration.Services;

namespace UserRegistration.Controllers
{
    [ApiController]
    [Route("api/[Controller]/[Action]")]
    public class UserController : ControllerBase
    {
        private readonly UserService _userService;
        private readonly JwtService _jwtService;

        public UserController(UserService userService, JwtService jwtService)
        {
            _userService = userService;
            _jwtService = jwtService;
        }

        [HttpPost]
        public async Task<ActionResult<UserResponseDto>> Register([FromBody] RegisterRequestDto request)
        {
            var user = new User
            {
                UserName = request.UserName,
                Email = request.Email,
                DateOfBirth = request.DateOfBirth,
                Password = PasswordHash.Create(request.Password)
            };

            if (!await _userService.TryCreateAsync(user))
                return Conflict(new { message = "That username or email is already in use." });

            return Ok(new UserResponseDto
            {
                Id = user.Id,
                UserName = user.UserName,
                DateOfBirth = user.DateOfBirth,
                Email = user.Email
            });
        }

        [HttpPost]
        public async Task<IActionResult> Login([FromBody] LoginModel loginModel)
        {
            var token = await _jwtService.AuthenticateAsync(loginModel);

            if (token is null) return Unauthorized();

            return Ok(token);
        }

        [HttpPost]
        public async Task<IActionResult> RefreshToken([FromBody] Tokens token)
        {
            var refreshed = await _jwtService.RefreshAsync(token);

            if (refreshed is null) return Unauthorized();

            return Ok(refreshed);
        }

        [Authorize]
        [HttpGet]
        public async Task<List<UserResponseDto>> Get()
        {
            var users = await _userService.GetAsync();

            return users.Select(x => new UserResponseDto
            {
                Id = x.Id,
                UserName = x.UserName,
                DateOfBirth = x.DateOfBirth,
                Email = x.Email
            }).ToList();
        }

        [Authorize]
        [HttpGet("{id:length(24)}")]
        public async Task<ActionResult<UserResponseDto>> Get(string id)
        {
            var user = await _userService.GetAsync(id);

            if (user is null) return NotFound();

            return new UserResponseDto
            {
                Id = user.Id,
                UserName = user.UserName,
                DateOfBirth = user.DateOfBirth,
                Email = user.Email
            };
        }

        [Authorize]
        [HttpDelete("{id:length(24)}")]
        public async Task<IActionResult> Delete(string id)
        {
            var user = await _userService.GetAsync(id);

            if (user is null) return NotFound();

            await _userService.RemoveAsync(id);

            return NoContent();
        }

        [Authorize]
        [HttpPut("{id:length(24)}")]
        public async Task<ActionResult> Update(string id, [FromBody] UpdateUserRequestDto userUpdateObj)
        {
            var user = await _userService.GetAsync(id);

            if (user is null) return NotFound();

            user.Email = userUpdateObj.Email;
            user.DateOfBirth = userUpdateObj.DateOfBirth;

            await _userService.UpdateAsync(user);

            return NoContent();
        }
    }
}