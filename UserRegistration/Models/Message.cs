using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace UserRegistration.Models
{
    public class Message
    {
        [BsonRepresentation(BsonType.ObjectId), BsonId]
        public string? Id { get; set; }

        [BsonRepresentation(BsonType.ObjectId), BsonElement]
        public string ConversationId { get; set; } = string.Empty;

        [BsonElement]
        public string From { get; set; } = string.Empty;

        [BsonElement]
        public string Text { get; set; } = string.Empty;

        [BsonElement]
        public DateTime SentAt { get; set; }

        [BsonElement]
        public string ClientMessageId { get; set; } = string.Empty;

        [BsonElement, BsonIgnoreIfNull]
        public Attachment? Attachment { get; set; }
    }
}