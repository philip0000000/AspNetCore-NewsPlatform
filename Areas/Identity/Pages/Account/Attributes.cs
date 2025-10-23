using System.ComponentModel.DataAnnotations;

namespace AFHP_NewsSite.Areas.Identity.Pages.Account
{
    // Custom validator for age check
    public class AgeCheckAttribute : ValidationAttribute
    {
        public int minAge { get; set; }

        public AgeCheckAttribute(int age)
        {
            minAge = age;
        }

        // TODO: Fix null reference warnings
        protected override ValidationResult IsValid(object value, ValidationContext validationContext)
        {
            var dob = value as DateOnly?;

            if (dob == null)
                return ValidationResult.Success;

            var now = DateTime.Now;
            var age = now.Year - dob.Value.Year;
            if (dob.Value.Month < now.Month || (dob.Value.Month == now.Month && dob.Value.Day < now.Day))
                age--;

            if (age >= minAge)
                return ValidationResult.Success;

            return new ValidationResult($"To register an account you must be over {minAge} years old.");
        }
    }
}
