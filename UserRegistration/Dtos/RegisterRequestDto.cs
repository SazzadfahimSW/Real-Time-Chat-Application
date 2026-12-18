using System.ComponentModel.DataAnnotations;
using UserRegistration.Validator;

namespace UserRegistration.Dtos
{
    public class RegisterRequestDto
    {
        [Required, UserNameUnique]
        public string UserName { get; set; } = string.Empty;

        [Required, MinLength(8)]
        [RegularExpression(@"^((?=.*[a-z])(?=.*[A-Z])(?=.*\d)).+$",
            ErrorMessage = "Password must contain a lowercase letter, an uppercase letter and a digit")]
        public string Password { get; set; } = string.Empty;

        [Required, MinimumAgeValidator(18, ErrorMessage = "Age Must be 18+")]
        public DateTime DateOfBirth { get; set; }

        [Required, EmailAddress(ErrorMessage = "Please Enter Valid Email"), EmailUserUnique]
        public string Email { get; set; } = string.Empty;
    }
}