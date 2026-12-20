using RabbitMQ.Client;

namespace UserRegistration.Messaging
{
    public class RabbitConnection : IAsyncDisposable
    {
        public const string Exchange = "chat.events";
        public const string DeadLetterExchange = "chat.events.dlx";
        public const string UnreadQueue = "chat.unread";
        public const string UnreadDeadLetterQueue = "chat.unread.dlq";
        public const string MessageSentRoutingKey = "message.sent";

        private readonly SemaphoreSlim _gate = new(1, 1);
        private readonly string _connectionString;
        private IConnection? _connection;

        public RabbitConnection(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("RabbitMq")
                ?? throw new InvalidOperationException("ConnectionStrings:RabbitMq is not configured");
        }

        public async Task<IConnection> GetAsync(CancellationToken cancellationToken = default)
        {
            if (_connection is { IsOpen: true }) return _connection;

            await _gate.WaitAsync(cancellationToken);

            try
            {
                if (_connection is { IsOpen: true }) return _connection;

                if (_connection is not null) await _connection.DisposeAsync();

                var factory = new ConnectionFactory
                {
                    Uri = new Uri(_connectionString),
                    AutomaticRecoveryEnabled = true,
                    TopologyRecoveryEnabled = true
                };

                _connection = await factory.CreateConnectionAsync(cancellationToken);

                await DeclareTopologyAsync(_connection, cancellationToken);

                return _connection;
            }
            finally
            {
                _gate.Release();
            }
        }

        private static async Task DeclareTopologyAsync(
            IConnection connection, CancellationToken cancellationToken)
        {
            await using var channel = await connection.CreateChannelAsync(
                cancellationToken: cancellationToken);

            await channel.ExchangeDeclareAsync(Exchange, ExchangeType.Topic,
                durable: true, autoDelete: false, cancellationToken: cancellationToken);

            await channel.ExchangeDeclareAsync(DeadLetterExchange, ExchangeType.Topic,
                durable: true, autoDelete: false, cancellationToken: cancellationToken);

            await channel.QueueDeclareAsync(UnreadDeadLetterQueue,
                durable: true, exclusive: false, autoDelete: false,
                cancellationToken: cancellationToken);

            await channel.QueueBindAsync(UnreadDeadLetterQueue, DeadLetterExchange,
                MessageSentRoutingKey, cancellationToken: cancellationToken);

            await channel.QueueDeclareAsync(UnreadQueue,
                durable: true, exclusive: false, autoDelete: false,
                arguments: new Dictionary<string, object?>
                {
                    ["x-dead-letter-exchange"] = DeadLetterExchange
                },
                cancellationToken: cancellationToken);

            await channel.QueueBindAsync(UnreadQueue, Exchange,
                MessageSentRoutingKey, cancellationToken: cancellationToken);
        }

        public async ValueTask DisposeAsync()
        {
            if (_connection is not null) await _connection.DisposeAsync();

            _gate.Dispose();

            GC.SuppressFinalize(this);
        }
    }
}