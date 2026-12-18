using StackExchange.Redis;
using UserRegistration.Dtos;

namespace UserRegistration.Services
{
    public class RedisCacheService
    {
        private const string OnlineUserKeyPrefix = "dopamine_onlineUser:";

        private readonly IConnectionMultiplexer _connection;
        private readonly UserService _userService;

        public RedisCacheService(IConnectionMultiplexer connection, UserService userService)
        {
            _connection = connection;
            _userService = userService;
        }

        public async Task<List<UserResponseDto>> OnlineUsersAsync()
        {
            var online = new List<UserResponseDto>();
            var endpoints = _connection.GetEndPoints();

            if (endpoints.Length == 0) return online;

            var server = _connection.GetServer(endpoints[0]);

            foreach (var key in server.Keys(pattern: OnlineUserKeyPrefix + "*"))
            {
                var name = key.ToString()[OnlineUserKeyPrefix.Length..];

                if (string.IsNullOrWhiteSpace(name)) continue;

                var user = await _userService.FindByUserNameAsync(name);

                if (user is null) continue;

                online.Add(new UserResponseDto
                {
                    Id = user.Id,
                    UserName = user.UserName,
                    DateOfBirth = user.DateOfBirth,
                    Email = user.Email
                });
            }

            return online;
        }
    }
}