using System.ComponentModel.DataAnnotations;

namespace UserRegistration.Dtos
{
    public class UploadTicketRequest
    {
        [Required]
        public string ConversationId { get; set; } = string.Empty;

        [Required, MaxLength(200)]
        public string FileName { get; set; } = string.Empty;

        [Required, MaxLength(120)]
        public string ContentType { get; set; } = string.Empty;

        [Range(1, long.MaxValue)]
        public long Size { get; set; }
    }
}