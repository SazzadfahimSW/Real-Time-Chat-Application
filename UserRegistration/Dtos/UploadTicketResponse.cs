namespace UserRegistration.Dtos
{
    public class UploadTicketResponse
    {
        public string Key { get; set; } = string.Empty;
        public string UploadUrl { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
    }
}