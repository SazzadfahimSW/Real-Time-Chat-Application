namespace UserRegistration.Dtos
{
    public class MessagePageDto
    {
        public List<MessageDto> Items { get; set; } = [];
        public string? NextCursor { get; set; }
        public bool HasMore { get; set; }
    }
}