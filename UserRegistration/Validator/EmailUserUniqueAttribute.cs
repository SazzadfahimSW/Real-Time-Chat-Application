using System.ComponentModel.DataAnnotations;
using UserRegistration.Services;

namespace UserRegistration.Validator
{
    public class EmailUserUniqueAttribute : ValidationAttribute
    {
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            if (value is not string email || string.IsNullOrWhiteSpace(email))
                return ValidationResult.Success;

            if (validationContext.GetService(typeof(UserService)) is not UserService userService)
                throw new InvalidOperationException("UserService is not registered");

            return userService.FindByEmail(email) is null
                ? ValidationResult.Success
                : new ValidationResult(GetErrorMessage(email));
        }

        public string GetErrorMessage(string email) => $"Email {email} is already in use.";
    }
}