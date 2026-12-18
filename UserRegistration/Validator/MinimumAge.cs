using System.ComponentModel.DataAnnotations;

namespace UserRegistration.Validator
{
    public class MinimumAgeValidator : ValidationAttribute
    {
        private readonly int _minimumAge;

        public MinimumAgeValidator(int minimumAge)
        {
            _minimumAge = minimumAge;
            ErrorMessage = $"Age must be {minimumAge}+";
        }

        public override bool IsValid(object? value)
        {
            if (value is null) return false;

            if (!DateTime.TryParse(value.ToString(), out var date)) return false;

            return date.Date.AddYears(_minimumAge) <= DateTime.UtcNow.Date;
        }
    }
}