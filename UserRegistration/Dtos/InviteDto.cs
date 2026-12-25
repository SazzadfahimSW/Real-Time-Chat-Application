namespace UserRegistration.Dtos
{
    public class InviteDto
    {
        public string Token { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}