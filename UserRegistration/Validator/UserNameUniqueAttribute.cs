using System.ComponentModel.DataAnnotations;
using UserRegistration.Services;

namespace UserRegistration.Validator
{
    public class UserNameUniqueAttribute : ValidationAttribute
    {
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            if (value is not string userName || string.IsNullOrWhiteSpace(userName))
                return ValidationResult.Success;

            if (validationContext.GetService(typeof(UserService)) is not UserService userService)
                throw new InvalidOperationException("UserService is not registered");

            return userService.FindByUserName(userName) is null
                ? ValidationResult.Success
                : new ValidationResult(GetErrorMessage(userName));
        }

        public string GetErrorMessage(string userName) => $"User Name {userName} is already in use.";
    }
}