namespace UserRegistration.Models
{
    public class DatabaseSetting
    {
        public string ConnectionString { get; set; } = null!;

        public string DatabaseName { get; set; } = null!;

        public string UserCollectionName { get; set; } = null!;

        public string MessageCollectionName { get; set; } = null!;

        public string ConversationCollectionName { get; set; } = null!;
    }
}