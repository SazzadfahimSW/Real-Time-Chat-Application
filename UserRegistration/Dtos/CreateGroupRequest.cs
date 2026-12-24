using System.ComponentModel.DataAnnotations;

namespace UserRegistration.Dtos
{
    public class CreateGroupRequest
    {
        [Required, MinLength(1), MaxLength(60)]
        public string Name { get; set; } = string.Empty;

        [Required, MinLength(1)]
        public List<string> Members { get; set; } = [];
    }
}