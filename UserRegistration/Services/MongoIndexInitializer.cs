using MongoDB.Driver;
using UserRegistration.Models;

namespace UserRegistration.Services
{
    public class MongoIndexInitializer : IHostedService
    {
        private readonly UserService _userService;

        public MongoIndexInitializer(UserService userService)
        {
            _userService = userService;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            var indexes = new[]
            {
                new CreateIndexModel<User>(
                    Builders<User>.IndexKeys.Ascending(x => x.UserName),
                    new CreateIndexOptions
                    {
                        Name = "ux_user_username",
                        Unique = true,
                        Collation = UserService.CaseInsensitive
                    }),
                new CreateIndexModel<User>(
                    Builders<User>.IndexKeys.Ascending(x => x.Email),
                    new CreateIndexOptions
                    {
                        Name = "ux_user_email",
                        Unique = true,
                        Collation = UserService.CaseInsensitive
                    })
            };

            await _userService.Users().Indexes.CreateManyAsync(indexes, cancellationToken);
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}