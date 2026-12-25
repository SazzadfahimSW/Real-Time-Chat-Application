namespace UserRegistration.Dtos
{
    public class InvitePreviewDto
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int MemberCount { get; set; }
        public bool AlreadyMember { get; set; }
    }
}