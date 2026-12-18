using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace UserRegistration.Models
{
    public class User
    {
        [BsonRepresentation(BsonType.ObjectId), BsonId]
        public string? Id { get; set; }

        [BsonElement]
        public string? UserName { get; set; }

        [BsonElement]
        public string? Password { get; set; }

        [BsonElement]
        public DateTime DateOfBirth { get; set; }

        [BsonElement]
        public string? Email { get; set; }

        public RefreshToken? refreshToken { get; set; }
    }
}