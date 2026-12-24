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
        private readonly ConversationService _conversations;
        private readonly EventPublisher _publisher;

        public ChatHub(
            PresenceTracker presence,
            MessageService messages,
            ConversationService conversations,
            EventPublisher publisher)
        {
            _presence = presence;
            _messages = messages;
            _conversations = conversations;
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

        public async Task<MessageDto> Send(string conversationId, string text, string? clientMessageId)
        {
            if (string.IsNullOrWhiteSpace(conversationId))
                throw new HubException("Conversation is required");

            if (string.IsNullOrWhiteSpace(text))
                throw new HubException("Message text is required");

            if (text.Length > MaxMessageLength)
                throw new HubException($"Message exceeds {MaxMessageLength} characters");

            var sender = UserName();

            var conversation = await _conversations.GetIfMemberAsync(conversationId, sender)
                ?? throw new HubException("Conversation not found");

            var stored = await _messages.AppendAsync(
                conversation.Id!, sender, text.Trim(), clientMessageId);

            var dto = new MessageDto
            {
                Id = stored.Id,
                ConversationId = stored.ConversationId,
                From = stored.From,
                Text = stored.Text,
                SentAt = stored.SentAt,
                ClientMessageId = stored.ClientMessageId
            };

            var connections = new List<string>();

            foreach (var member in conversation.Members)
                connections.AddRange(await _presence.ConnectionsForAsync(member));

            var targets = connections
                .Distinct(StringComparer.Ordinal)
                .Where(id => !string.Equals(id, Context.ConnectionId, StringComparison.Ordinal))
                .ToArray();

            if (targets.Length > 0)
                await Clients.Clients(targets).SendAsync("ReceiveMessage", dto);

            await _publisher.PublishMessageSentAsync(new MessageSentEvent
            {
                MessageId = stored.Id!,
                ConversationId = stored.ConversationId,
                From = stored.From,
                SentAt = stored.SentAt
            });

            return dto;
        }

        private string UserName() =>
            Context.User?.Identity?.Name
            ?? throw new HubException("Authenticated connection has no name claim");
    }
}