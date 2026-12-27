using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using UserRegistration.Dtos;
using UserRegistration.Messaging;
using UserRegistration.Models;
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
        private readonly StorageService _storage;
        private readonly EventPublisher _publisher;

        public ChatHub(
            PresenceTracker presence,
            MessageService messages,
            ConversationService conversations,
            StorageService storage,
            EventPublisher publisher)
        {
            _presence = presence;
            _messages = messages;
            _conversations = conversations;
            _storage = storage;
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

        public async Task<MessageDto> Send(
            string conversationId, string text, string? clientMessageId, AttachmentDto? attachment)
        {
            if (string.IsNullOrWhiteSpace(conversationId))
                throw new HubException("Conversation is required");

            var body = (text ?? string.Empty).Trim();

            if (body.Length == 0 && attachment is null)
                throw new HubException("Message text or an attachment is required");

            if (body.Length > MaxMessageLength)
                throw new HubException($"Message exceeds {MaxMessageLength} characters");

            var sender = UserName();

            var conversation = await _conversations.GetIfMemberAsync(conversationId, sender)
                ?? throw new HubException("Conversation not found");

            var stored = attachment is null
                ? null
                : await VerifyAttachmentAsync(conversation.Id!, attachment);

            var message = await _messages.AppendAsync(
                conversation.Id!, sender, body, clientMessageId, stored);

            var dto = new MessageDto
            {
                Id = message.Id,
                ConversationId = message.ConversationId,
                From = message.From,
                Text = message.Text,
                SentAt = message.SentAt,
                ClientMessageId = message.ClientMessageId,
                Attachment = Map(message.Attachment)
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
                MessageId = message.Id!,
                ConversationId = message.ConversationId,
                From = message.From,
                SentAt = message.SentAt
            });

            return dto;
        }

        private async Task<Attachment> VerifyAttachmentAsync(
            string conversationId, AttachmentDto attachment)
        {
            if (!_storage.IsConfigured)
                throw new HubException("Attachments are unavailable right now");

            if (StorageService.ConversationOf(attachment.Key) != conversationId)
                throw new HubException("Attachment does not belong to this conversation");

            var actual = await _storage.DescribeAsync(attachment.Key)
                ?? throw new HubException("Attachment was not uploaded");

            if (actual.Size > _storage.MaxBytes || !StorageService.IsAllowed(actual.ContentType))
            {
                await _storage.DeleteAsync(attachment.Key);
                throw new HubException("Attachment was rejected");
            }

            return new Attachment
            {
                Key = attachment.Key,
                FileName = Path.GetFileName(attachment.FileName),
                ContentType = actual.ContentType,
                Size = actual.Size
            };
        }

        private static AttachmentDto? Map(Attachment? attachment) =>
            attachment is null
                ? null
                : new AttachmentDto
                {
                    Key = attachment.Key,
                    FileName = attachment.FileName,
                    ContentType = attachment.ContentType,
                    Size = attachment.Size,
                    IsImage = StorageService.IsImage(attachment.ContentType)
                };

        private string UserName() =>
            Context.User?.Identity?.Name
            ?? throw new HubException("Authenticated connection has no name claim");
    }
}