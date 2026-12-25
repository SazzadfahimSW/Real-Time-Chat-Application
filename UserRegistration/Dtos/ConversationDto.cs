namespace UserRegistration.Dtos
{
    public class ConversationDto
    {
        public string Id { get; set; } = string.Empty;
        public string Kind { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public List<string> Members { get; set; } = [];
        public string CreatedBy { get; set; } = string.Empty;
        public string LastMessage { get; set; } = string.Empty;
        public string LastFrom { get; set; } = string.Empty;
        public bool LastFromMe { get; set; }
        public DateTime? SentAt { get; set; }
        public long Unread { get; set; }
    }
}