namespace UserRegistration.Models
{
    public class RefreshToken
    {
        public string? Token { get; set; }
        public DateTime ExpireDate { get; set; }
    }
}