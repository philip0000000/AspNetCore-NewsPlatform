using System.ComponentModel.DataAnnotations;
using AFHP_NewsSite.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace AFHP_NewsSite.ViewModels.Payment
{
    public class CardPaymentVM
    {
        public string? Redirect { get; set; }

        [ValidateNever]
        public ApplicationUser User { get; set; }

        [Required]
        public string Type { get; set; } = string.Empty;

        [Required(ErrorMessage = "Card number is required.")]
        [Display(Name="Card Number")]
        [RegularExpression(@"^(\d{4}\s?){4}$", ErrorMessage = "Card number must be exactly 16 digits.")]
        public string CardNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Expiry date is required.")]
        [Display(Name = "Expiry Date")]
        [RegularExpression(@"^(0[1-9]|1[0-2])\/\d{2}$", ErrorMessage = "Expiry date must be in MM/YY format.")]
        public string ExpiryDate { get; set; } = string.Empty;

        [Required(ErrorMessage = "CVV is required.")]
        [Display(Name = "CVV")]
        [RegularExpression(@"^\d{3}$", ErrorMessage = "CVV must be 3 digits.")]
        public string CVV { get; set; } = string.Empty;

        [Required(ErrorMessage = "Cardholder name is required.")]
        [Display(Name = "Cardholder Name")]
        [StringLength(100, ErrorMessage = "Cardholder name cannot exceed 100 characters.")]
        public string CardholderName { get; set; } = string.Empty;
    }
}
