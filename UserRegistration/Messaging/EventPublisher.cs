using System.Text.Json;
using RabbitMQ.Client;

namespace UserRegistration.Messaging
{
    public class EventPublisher
    {
        private readonly RabbitConnection _rabbit;
        private readonly ILogger<EventPublisher> _logger;
        private readonly SemaphoreSlim _gate = new(1, 1);

        private IChannel? _channel;

        public EventPublisher(RabbitConnection rabbit, ILogger<EventPublisher> logger)
        {
            _rabbit = rabbit;
            _logger = logger;
        }

        public async Task PublishMessageSentAsync(
            MessageSentEvent payload, CancellationToken cancellationToken = default)
        {
            await _gate.WaitAsync(cancellationToken);

            try
            {
                var channel = await EnsureChannelAsync(cancellationToken);

                var properties = new BasicProperties
                {
                    Persistent = true,
                    ContentType = "application/json",
                    MessageId = payload.MessageId,
                    Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds())
                };

                await channel.BasicPublishAsync(
                    exchange: RabbitConnection.Exchange,
                    routingKey: RabbitConnection.MessageSentRoutingKey,
                    mandatory: true,
                    basicProperties: properties,
                    body: JsonSerializer.SerializeToUtf8Bytes(payload),
                    cancellationToken: cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Failed to publish message.sent for {MessageId}", payload.MessageId);
            }
            finally
            {
                _gate.Release();
            }
        }

        private async Task<IChannel> EnsureChannelAsync(CancellationToken cancellationToken)
        {
            if (_channel is { IsOpen: true }) return _channel;

            if (_channel is not null) await _channel.DisposeAsync();

            var connection = await _rabbit.GetAsync(cancellationToken);

            _channel = await connection.CreateChannelAsync(
                new CreateChannelOptions(
                    publisherConfirmationsEnabled: true,
                    publisherConfirmationTrackingEnabled: true),
                cancellationToken);

            return _channel;
        }
    }
}