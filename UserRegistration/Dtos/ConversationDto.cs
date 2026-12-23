namespace UserRegistration.Dtos
{
    public class ConversationDto
    {
        public string UserName { get; set; } = string.Empty;
        public string LastMessage { get; set; } = string.Empty;
        public bool LastFromMe { get; set; }
        public DateTime SentAt { get; set; }
        public long Unread { get; set; }
    }
}