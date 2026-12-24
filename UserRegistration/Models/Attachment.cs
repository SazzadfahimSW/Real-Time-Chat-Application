using MongoDB.Bson.Serialization.Attributes;

namespace UserRegistration.Models
{
    public class Attachment
    {
        [BsonElement]
        public string Key { get; set; } = string.Empty;

        [BsonElement]
        public string FileName { get; set; } = string.Empty;

        [BsonElement]
        public string ContentType { get; set; } = string.Empty;

        [BsonElement]
        public long Size { get; set; }
    }
}