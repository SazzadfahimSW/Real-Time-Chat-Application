using System.ComponentModel.DataAnnotations;
using UserRegistration.Services;

namespace UserRegistration.Validator
{
    public class EmailUserUniqueDtoAttribute : ValidationAttribute
    {
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            if (value is not string email || string.IsNullOrWhiteSpace(email))
                return ValidationResult.Success;

            if (validationContext.GetService(typeof(UserService)) is not UserService userService)
                throw new InvalidOperationException("UserService is not registered");

            var existing = userService.FindByEmail(email);

            if (existing is null) return ValidationResult.Success;

            var userName = validationContext.ObjectType
                .GetProperty("UserName")?
                .GetValue(validationContext.ObjectInstance) as string;

            return string.Equals(existing.UserName, userName, StringComparison.OrdinalIgnoreCase)
                ? ValidationResult.Success
                : new ValidationResult(GetErrorMessage(email));
        }

        public string GetErrorMessage(string email) => $"Email {email} is already in use.";
    }
}