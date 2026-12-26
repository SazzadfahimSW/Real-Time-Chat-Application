using Microsoft.Extensions.Options;
using MongoDB.Driver;
using Testcontainers.MongoDb;
using UserRegistration.Models;
using UserRegistration.Services;
using Xunit;

namespace UserRegistration.Tests;

public class MongoFixture : IAsyncLifetime
{
    private readonly MongoDbContainer _container = new MongoDbBuilder()
        .WithImage("mongo:7")
        .Build();

    public IMongoClient Client { get; private set; } = null!;

    public DatabaseSetting Setting { get; } = new()
    {
        ConnectionString = string.Empty,
        DatabaseName = "chat_tests",
        UserCollectionName = "Users",
        MessageCollectionName = "Messages",
        ConversationCollectionName = "Conversations"
    };

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        Client = new MongoClient(_container.GetConnectionString());

        await NewMessageService().Messages().Indexes.CreateOneAsync(
            new CreateIndexModel<Message>(
                Builders<Message>.IndexKeys
                    .Ascending(x => x.ConversationId)
                    .Ascending(x => x.ClientMessageId),
                new CreateIndexOptions { Name = "ux_message_client_id", Unique = true }));
    }

    public MessageService NewMessageService() =>
        new(Client, Options.Create(Setting));

    public IMongoCollection<Message> Messages() =>
        Client.GetDatabase(Setting.DatabaseName)
            .GetCollection<Message>(Setting.MessageCollectionName);

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();
}

[CollectionDefinition(nameof(MongoCollection))]
public class MongoCollection : ICollectionFixture<MongoFixture>;
