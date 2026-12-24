using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using UserRegistration.Services;

namespace UserRegistration.Messaging
{
    public class UnreadCountConsumer : BackgroundService
    {
        private readonly RabbitConnection _rabbit;
        private readonly UnreadService _unread;
        private readonly ConversationService _conversations;
        private readonly ILogger<UnreadCountConsumer> _logger;

        public UnreadCountConsumer(
            RabbitConnection rabbit,
            UnreadService unread,
            ConversationService conversations,
            ILogger<UnreadCountConsumer> logger)
        {
            _rabbit = rabbit;
            _unread = unread;
            _conversations = conversations;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ConsumeAsync(stoppingToken);
                    return;
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Unread consumer stopped, retrying in 5 seconds");

                    try
                    {
                        await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                    }
                    catch (OperationCanceledException)
                    {
                        return;
                    }
                }
            }
        }

        private async Task ConsumeAsync(CancellationToken stoppingToken)
        {
            var connection = await _rabbit.GetAsync(stoppingToken);

            await using var channel = await connection.CreateChannelAsync(
                cancellationToken: stoppingToken);

            await channel.BasicQosAsync(
                prefetchSize: 0, prefetchCount: 10, global: false,
                cancellationToken: stoppingToken);

            var consumer = new AsyncEventingBasicConsumer(channel);

            consumer.ReceivedAsync += async (_, ea) =>
            {
                try
                {
                    var payload = JsonSerializer.Deserialize<MessageSentEvent>(ea.Body.Span)
                        ?? throw new InvalidOperationException("Empty payload");

                    if (string.IsNullOrWhiteSpace(payload.ConversationId))
                        throw new InvalidOperationException("Payload missing ConversationId");

                    var conversation = await _conversations.GetAsync(payload.ConversationId)
                        ?? throw new InvalidOperationException("Conversation no longer exists");

                    foreach (var member in conversation.Members)
                    {
                        if (string.Equals(member, payload.From, StringComparison.OrdinalIgnoreCase))
                            continue;

                        await _unread.IncrementAsync(member, payload.ConversationId);
                    }

                    await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex,
                        "Dead-lettering delivery {DeliveryTag} from {Queue}",
                        ea.DeliveryTag, RabbitConnection.UnreadQueue);

                    await channel.BasicNackAsync(
                        ea.DeliveryTag, multiple: false, requeue: false, stoppingToken);
                }
            };

            await channel.BasicConsumeAsync(
                queue: RabbitConnection.UnreadQueue,
                autoAck: false,
                consumer: consumer,
                cancellationToken: stoppingToken);

            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
    }
}