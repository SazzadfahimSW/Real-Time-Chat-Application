using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using UserRegistration.Dtos;
using UserRegistration.Messaging;
using UserRegistration.Services;

namespace UserRegistration.Hubs
{
    [Authorize]
    public class ChatHub : Hub
    {
        private const int MaxMessageLength = 4000;

        private readonly PresenceTracker _presence;
        private readonly MessageService _messages;
        private readonly UserService _users;
        private readonly EventPublisher _publisher;

        public ChatHub(
            PresenceTracker presence,
            MessageService messages,
            UserService users,
            EventPublisher publisher)
        {
            _presence = presence;
            _messages = messages;
            _users = users;
            _publisher = publisher;
        }

        public override async Task OnConnectedAsync()
        {
            var userName = UserName();

            if (await _presence.ConnectAsync(userName, Context.ConnectionId))
                await Clients.Others.SendAsync("UserOnline", userName);

            await Clients.Caller.SendAsync("OnlineUsers", await _presence.OnlineUsersAsync());

            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var userName = UserName();

            if (await _presence.DisconnectAsync(userName, Context.ConnectionId))
                await Clients.Others.SendAsync("UserOffline", userName);

            await base.OnDisconnectedAsync(exception);
        }

        public async Task<MessageDto> SendToUser(string recipient, string text, string? clientMessageId)
        {
            if (string.IsNullOrWhiteSpace(recipient))
                throw new HubException("Recipient is required");

            if (string.IsNullOrWhiteSpace(text))
                throw new HubException("Message text is required");

            if (text.Length > MaxMessageLength)
                throw new HubException($"Message exceeds {MaxMessageLength} characters");

            var sender = UserName();

            var target = await _users.FindByUserNameAsync(recipient)
                ?? throw new HubException("Recipient does not exist");

            var stored = await _messages.AppendAsync(sender, target.UserName!, text, clientMessageId);

            var dto = new MessageDto
            {
                Id = stored.Id,
                From = stored.From,
                To = stored.To,
                Text = stored.Text,
                SentAt = stored.SentAt,
                ClientMessageId = stored.ClientMessageId
            };

            var recipientConnections = await _presence.ConnectionsForAsync(target.UserName!);
            var senderConnections = await _presence.ConnectionsForAsync(sender);

            var targets = recipientConnections
                .Concat(senderConnections)
                .Distinct(StringComparer.Ordinal)
                .Where(x => !string.Equals(x, Context.ConnectionId, StringComparison.Ordinal))
                .ToArray();

            if (targets.Length > 0)
                await Clients.Clients(targets).SendAsync("ReceiveMessage", dto);

            await _publisher.PublishMessageSentAsync(new MessageSentEvent
            {
                MessageId = stored.Id!,
                ConversationId = stored.ConversationId,
                From = stored.From,
                To = stored.To,
                SentAt = stored.SentAt
            });

            return dto;
        }

        private string UserName() =>
            Context.User?.Identity?.Name
            ?? throw new HubException("Authenticated connection has no name claim");
    }
}