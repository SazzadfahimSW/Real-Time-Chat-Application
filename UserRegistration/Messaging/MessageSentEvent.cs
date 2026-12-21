namespace UserRegistration.Messaging
{
    public class MessageSentEvent
    {
        public string MessageId { get; set; } = string.Empty;
        public string ConversationId { get; set; } = string.Empty;
        public string From { get; set; } = string.Empty;
        public string To { get; set; } = string.Empty;
        public DateTime SentAt { get; set; }
    }
}