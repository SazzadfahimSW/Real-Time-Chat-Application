using MongoDB.Bson;
using MongoDB.Driver;
using UserRegistration.Models;

namespace UserRegistration.Services
{
    public class MongoIndexInitializer : IHostedService
    {
        private readonly UserService _userService;
        private readonly MessageService _messageService;
        private readonly ConversationService _conversationService;

        public MongoIndexInitializer(
            UserService userService,
            MessageService messageService,
            ConversationService conversationService)
        {
            _userService = userService;
            _messageService = messageService;
            _conversationService = conversationService;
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

            var conversationIndexes = new[]
            {
                new CreateIndexModel<Conversation>(
                    Builders<Conversation>.IndexKeys.Ascending(x => x.DirectKey),
                    new CreateIndexOptions<Conversation>
                    {
                        Name = "ux_conversation_direct",
                        Unique = true,
                        PartialFilterExpression =
                            Builders<Conversation>.Filter.Type(x => x.DirectKey, BsonType.String)
                    }),
                new CreateIndexModel<Conversation>(
                    Builders<Conversation>.IndexKeys.Ascending(x => x.Members),
                    new CreateIndexOptions { Name = "ix_conversation_members" }),
                new CreateIndexModel<Conversation>(
                    Builders<Conversation>.IndexKeys.Ascending(x => x.InviteToken),
                    new CreateIndexOptions<Conversation>
                    {
                        Name = "ux_conversation_invite",
                        Unique = true,
                        PartialFilterExpression =
                            Builders<Conversation>.Filter.Type(x => x.InviteToken, BsonType.String)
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
                        .Ascending(x => x.ConversationId)
                        .Ascending(x => x.ClientMessageId),
                    new CreateIndexOptions { Name = "ux_message_client_id", Unique = true }),
                new CreateIndexModel<Message>(
                    Builders<Message>.IndexKeys.Ascending("Attachment.Key"),
                    new CreateIndexOptions<Message>
                    {
                        Name = "ix_message_attachment_key",
                        Sparse = true
                    }
                )
            };


            await _userService.Users().Indexes.CreateManyAsync(userIndexes, cancellationToken);
            await _conversationService.Conversations().Indexes
                .CreateManyAsync(conversationIndexes, cancellationToken);
            await _messageService.Messages().Indexes
                .CreateManyAsync(messageIndexes, cancellationToken);
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}