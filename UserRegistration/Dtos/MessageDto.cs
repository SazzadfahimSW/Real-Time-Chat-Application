namespace UserRegistration.Dtos
{
    public class MessageDto
    {
        public string? Id { get; set; }
        public string ConversationId { get; set; } = string.Empty;
        public string From { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
        public DateTime SentAt { get; set; }
        public string ClientMessageId { get; set; } = string.Empty;
        public AttachmentDto? Attachment { get; set; }
    }
}