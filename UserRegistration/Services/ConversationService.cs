using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using System.Security.Cryptography;
using UserRegistration.Models;

namespace UserRegistration.Services
{
    public class ConversationService
    {
        private readonly IMongoCollection<Conversation> _conversations;

        public ConversationService(IMongoClient client, IOptions<DatabaseSetting> dbSetting)
        {
            var db = client.GetDatabase(dbSetting.Value.DatabaseName);
            _conversations = db.GetCollection<Conversation>(dbSetting.Value.ConversationCollectionName);
        }

        public IMongoCollection<Conversation> Conversations() => _conversations;

        public static string DirectKeyFor(string a, string b)
        {
            var left = a.ToLowerInvariant();
            var right = b.ToLowerInvariant();

            return string.CompareOrdinal(left, right) <= 0 ? $"{left}:{right}" : $"{right}:{left}";
        }

        public async Task<Conversation> GetOrCreateDirectAsync(string a, string b)
        {
            var key = DirectKeyFor(a, b);

            var existing = await _conversations
                .Find(Builders<Conversation>.Filter.Eq(x => x.DirectKey, key))
                .FirstOrDefaultAsync();

            if (existing is not null) return existing;

            var members = new[] { a.ToLowerInvariant(), b.ToLowerInvariant() }
                .Distinct()
                .ToList();

            var conversation = new Conversation
            {
                Kind = ConversationKind.Direct,
                DirectKey = key,
                Members = members,
                CreatedBy = a.ToLowerInvariant(),
                CreatedAt = DateTime.UtcNow
            };

            try
            {
                await _conversations.InsertOneAsync(conversation);
                return conversation;
            }
            catch (MongoWriteException ex)
                when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
            {
                return await _conversations
                    .Find(Builders<Conversation>.Filter.Eq(x => x.DirectKey, key))
                    .FirstAsync();
            }
        }

        public async Task<Conversation> CreateGroupAsync(
            string name, IEnumerable<string> members, string createdBy)
        {
            var owner = createdBy.ToLowerInvariant();

            var all = members
                .Where(member => !string.IsNullOrWhiteSpace(member))
                .Select(member => member.ToLowerInvariant())
                .Append(owner)
                .Distinct()
                .ToList();

            var conversation = new Conversation
            {
                Kind = ConversationKind.Group,
                DirectKey = null,
                Name = name.Trim(),
                Members = all,
                CreatedBy = owner,
                CreatedAt = DateTime.UtcNow
            };

            await _conversations.InsertOneAsync(conversation);

            return conversation;
        }

        public async Task<Conversation?> GetAsync(string id)
        {
            if (!ObjectId.TryParse(id, out _)) return null;

            return await _conversations
                .Find(Builders<Conversation>.Filter.Eq(x => x.Id, id))
                .FirstOrDefaultAsync();
        }

        public async Task<List<Conversation>> ForUserAsync(string userName)
        {
            return await _conversations
                .Find(Builders<Conversation>.Filter.AnyEq(
                    x => x.Members, userName.ToLowerInvariant()))
                .ToListAsync();
        }

        public async Task<Conversation?> GetIfMemberAsync(string id, string userName)
        {
            var conversation = await GetAsync(id);

            if (conversation is null) return null;

            return conversation.Members.Contains(userName.ToLowerInvariant())
                ? conversation
                : null;
        }

        public async Task<bool> AddMemberAsync(string id, string userName)
        {
            var result = await _conversations.UpdateOneAsync(
                Builders<Conversation>.Filter.And(
                    Builders<Conversation>.Filter.Eq(x => x.Id, id),
                    Builders<Conversation>.Filter.Eq(x => x.Kind, ConversationKind.Group)),
                Builders<Conversation>.Update.AddToSet(
                    x => x.Members, userName.ToLowerInvariant()));

            return result.ModifiedCount > 0;
        }

        public async Task<bool> RemoveMemberAsync(string id, string userName)
        {
            var result = await _conversations.UpdateOneAsync(
                Builders<Conversation>.Filter.And(
                    Builders<Conversation>.Filter.Eq(x => x.Id, id),
                    Builders<Conversation>.Filter.Eq(x => x.Kind, ConversationKind.Group)),
                Builders<Conversation>.Update.Pull(
                    x => x.Members, userName.ToLowerInvariant()));

            return result.ModifiedCount > 0;
        }
        public async Task<Conversation?> EnsureInviteAsync(string id)
        {
            var conversation = await GetAsync(id);

            if (conversation is null || conversation.Kind != ConversationKind.Group) return null;

            if (!string.IsNullOrEmpty(conversation.InviteToken)) return conversation;

            var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(18))
                .TrimEnd('=').Replace('+', '-').Replace('/', '_');

            var updated = await _conversations.FindOneAndUpdateAsync(
                Builders<Conversation>.Filter.And(
                    Builders<Conversation>.Filter.Eq(x => x.Id, id),
                    Builders<Conversation>.Filter.Eq(x => x.InviteToken, null)),
                Builders<Conversation>.Update
                    .Set(x => x.InviteToken, token)
                    .Set(x => x.InviteCreatedAt, DateTime.UtcNow),
                new FindOneAndUpdateOptions<Conversation> { ReturnDocument = ReturnDocument.After });

            return updated ?? await GetAsync(id);
        }

        public async Task RevokeInviteAsync(string id)
        {
            await _conversations.UpdateOneAsync(
                Builders<Conversation>.Filter.Eq(x => x.Id, id),
                Builders<Conversation>.Update
                    .Unset(x => x.InviteToken)
                    .Unset(x => x.InviteCreatedAt));
        }

        public async Task<Conversation?> ByInviteTokenAsync(string token)
        {
            if (string.IsNullOrWhiteSpace(token)) return null;

            return await _conversations
                .Find(Builders<Conversation>.Filter.Eq(x => x.InviteToken, token))
                .FirstOrDefaultAsync();
        }

        public async Task<Conversation?> JoinByInviteAsync(string token, string userName)
        {
            var conversation = await ByInviteTokenAsync(token);

            if (conversation is null) return null;

            await AddMemberAsync(conversation.Id!, userName);

            return await GetAsync(conversation.Id!);
        }
    }
}