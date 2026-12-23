using Microsoft.Extensions.Options;
using MongoDB.Driver;
using UserRegistration.Models;

namespace UserRegistration.Services
{
    public class MessageService
    {
        public const int MaxPageSize = 100;
        public const int DefaultPageSize = 50;

        private readonly IMongoCollection<Message> _messages;

        public MessageService(IOptions<DatabaseSetting> dbSetting)
        {
            var client = new MongoClient(dbSetting.Value.ConnectionString);
            var db = client.GetDatabase(dbSetting.Value.DatabaseName);
            _messages = db.GetCollection<Message>(dbSetting.Value.MessageCollectionName);
        }

        public IMongoCollection<Message> Messages() => _messages;

        public static string ConversationIdFor(string a, string b)
        {
            var left = a.ToLowerInvariant();
            var right = b.ToLowerInvariant();

            return string.CompareOrdinal(left, right) <= 0
                ? $"{left}:{right}"
                : $"{right}:{left}";
        }

        public async Task<Message> AppendAsync(
            string from, string to, string text, string? clientMessageId)
        {
            var participants = new[] { from.ToLowerInvariant(), to.ToLowerInvariant() }
                .Distinct()
                .ToList();

            var message = new Message
            {
                ConversationId = ConversationIdFor(from, to),
                Participants = participants,
                From = from,
                To = to,
                Text = text,
                SentAt = DateTime.UtcNow,
                ClientMessageId = string.IsNullOrWhiteSpace(clientMessageId)
                    ? Guid.NewGuid().ToString("N")
                    : clientMessageId
            };

            try
            {
                await _messages.InsertOneAsync(message);
                return message;
            }
            catch (MongoWriteException ex)
                when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
            {
                var existing = await _messages
                    .Find(Builders<Message>.Filter.And(
                        Builders<Message>.Filter.Eq(x => x.ConversationId, message.ConversationId),
                        Builders<Message>.Filter.Eq(x => x.ClientMessageId, message.ClientMessageId)))
                    .FirstOrDefaultAsync();

                return existing ?? message;
            }
        }

        public async Task<List<ConversationSummary>> ConversationsAsync(string userName, int limit)
        {
            var size = limit <= 0 ? DefaultPageSize : Math.Min(limit, MaxPageSize);

            return await _messages.Aggregate()
                .Match(Builders<Message>.Filter.AnyEq(
                    x => x.Participants, userName.ToLowerInvariant()))
                .SortByDescending(x => x.SentAt)
                .ThenByDescending(x => x.Id)
                .Group(x => x.ConversationId, group => new ConversationSummary
                {
                    ConversationId = group.Key,
                    From = group.First().From,
                    To = group.First().To,
                    Text = group.First().Text,
                    SentAt = group.First().SentAt
                })
                .SortByDescending(x => x.SentAt)
                .Limit(size)
                .ToListAsync();
        }

        public async Task<(List<Message> Items, string? NextCursor, bool HasMore)> HistoryAsync(
            string conversationId, int limit, string? cursor)
        {
            var size = PageSize(limit);

            var filter = Builders<Message>.Filter.Eq(x => x.ConversationId, conversationId);

            if (cursor is not null)
            {
                var (sentAt, id) = Decode(cursor);

                filter = Builders<Message>.Filter.And(filter, Builders<Message>.Filter.Or(
                    Builders<Message>.Filter.Lt(x => x.SentAt, sentAt),
                    Builders<Message>.Filter.And(
                        Builders<Message>.Filter.Eq(x => x.SentAt, sentAt),
                        Builders<Message>.Filter.Lt(x => x.Id, id))));
            }

            var page = await _messages
                .Find(filter)
                .Sort(Builders<Message>.Sort.Descending(x => x.SentAt).Descending(x => x.Id))
                .Limit(size + 1)
                .ToListAsync();

            var hasMore = page.Count > size;

            if (hasMore) page.RemoveAt(size);

            var next = page.Count > 0 && hasMore
                ? Cursor.Encode(page[^1].SentAt, page[^1].Id!)
                : null;

            return (page, next, hasMore);
        }

        public async Task<(List<Message> Items, string? NextCursor, bool HasMore)> SinceAsync(
            string userName, int limit, string? cursor)
        {
            var size = PageSize(limit);

            var filter = Builders<Message>.Filter.AnyEq(
                x => x.Participants, userName.ToLowerInvariant());

            if (cursor is not null)
            {
                var (sentAt, id) = Decode(cursor);

                filter = Builders<Message>.Filter.And(filter, Builders<Message>.Filter.Or(
                    Builders<Message>.Filter.Gt(x => x.SentAt, sentAt),
                    Builders<Message>.Filter.And(
                        Builders<Message>.Filter.Eq(x => x.SentAt, sentAt),
                        Builders<Message>.Filter.Gt(x => x.Id, id))));
            }

            var page = await _messages
                .Find(filter)
                .Sort(Builders<Message>.Sort.Ascending(x => x.SentAt).Ascending(x => x.Id))
                .Limit(size + 1)
                .ToListAsync();

            var hasMore = page.Count > size;

            if (hasMore) page.RemoveAt(size);

            var next = page.Count > 0
                ? Cursor.Encode(page[^1].SentAt, page[^1].Id!)
                : cursor;

            return (page, next, hasMore);
        }

        private static int PageSize(int limit) =>
            limit <= 0 ? DefaultPageSize : Math.Min(limit, MaxPageSize);

        private static (DateTime SentAt, string Id) Decode(string cursor)
        {
            if (!Cursor.TryDecode(cursor, out var sentAt, out var id))
                throw new FormatException("Malformed cursor");

            return (sentAt, id);
        }
    }
}