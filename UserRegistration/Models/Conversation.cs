using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace UserRegistration.Models
{
    public static class ConversationKind
    {
        public const string Direct = "direct";
        public const string Group = "group";
    }

    public class Conversation
    {
        [BsonRepresentation(BsonType.ObjectId), BsonId]
        public string? Id { get; set; }

        [BsonElement]
        public string Kind { get; set; } = ConversationKind.Direct;

        [BsonElement]
        public string? DirectKey { get; set; }

        [BsonElement]
        public string? Name { get; set; }

        [BsonElement]
        public List<string> Members { get; set; } = [];

        [BsonElement]
        public string CreatedBy { get; set; } = string.Empty;

        [BsonElement]
        public DateTime CreatedAt { get; set; }

        [BsonElement, BsonIgnoreIfNull]
        public string? InviteToken { get; set; }

        [BsonElement, BsonIgnoreIfNull]
        public DateTime? InviteCreatedAt { get; set; }
    }
}