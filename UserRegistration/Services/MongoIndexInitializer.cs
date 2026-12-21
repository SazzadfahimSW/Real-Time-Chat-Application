using MongoDB.Driver;
using UserRegistration.Models;

namespace UserRegistration.Services
{
    public class MongoIndexInitializer : IHostedService
    {
        private readonly UserService _userService;
        private readonly MessageService _messageService;

        public MongoIndexInitializer(UserService userService, MessageService messageService)
        {
            _userService = userService;
            _messageService = messageService;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            var userIndexes = new[]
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

            var messageIndexes = new[]
            {
                new CreateIndexModel<Message>(
                    Builders<Message>.IndexKeys
                        .Ascending(x => x.ConversationId)
                        .Descending(x => x.SentAt)
                        .Descending(x => x.Id),
                    new CreateIndexOptions { Name = "ix_message_conversation_sentat" }),
                new CreateIndexModel<Message>(
                    Builders<Message>.IndexKeys
                        .Ascending(x => x.Participants)
                        .Ascending(x => x.SentAt)
                        .Ascending(x => x.Id),
                    new CreateIndexOptions { Name = "ix_message_participants_sentat" }),
                new CreateIndexModel<Message>(
                    Builders<Message>.IndexKeys
                        .Ascending(x => x.ConversationId)
                        .Ascending(x => x.ClientMessageId),
                    new CreateIndexOptions { Name = "ux_message_client_id", Unique = true })
            };

            await _userService.Users().Indexes.CreateManyAsync(userIndexes, cancellationToken);
            await _messageService.Messages().Indexes.CreateManyAsync(messageIndexes, cancellationToken);
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}