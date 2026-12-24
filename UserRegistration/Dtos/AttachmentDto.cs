namespace UserRegistration.Dtos
{
    public class AttachmentDto
    {
        public string Key { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public long Size { get; set; }
        public bool IsImage { get; set; }
    }
}