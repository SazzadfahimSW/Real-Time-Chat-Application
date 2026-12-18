using System.ComponentModel.DataAnnotations;
using UserRegistration.Validator;

namespace UserRegistration.Dtos
{
    public class UpdateUserRequestDto
    {
        [Required]
        public string UserName { get; set; } = string.Empty;

        [Required, EmailAddress(ErrorMessage = "Please Enter Valid Email"), EmailUserUniqueDto]
        public string Email { get; set; } = string.Empty;

        [Required, MinimumAgeValidator(18)]
        public DateTime DateOfBirth { get; set; }
    }
}