using System.ComponentModel.DataAnnotations;
using AFHP_NewsSite.Models;

namespace AFHP_NewsSite.ViewModels
{
    public class CardPaymentVM
    {
        public ApplicationUser? User { get; set; }

        [Required(ErrorMessage = "Subscription type is required.")]
        public string Type { get; set; } = string.Empty;

        [Required(ErrorMessage = "Card number is required.")]
        [RegularExpression(@"^\d{16}$", ErrorMessage = "Card number must be exactly 16 digits.")]
        public string CardNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Expiry date is required.")]
        [RegularExpression(@"^(0[1-9]|1[0-2])\/\d{2}$", ErrorMessage = "Expiry date must be in MM/YY format.")]
        public string ExpiryDate { get; set; } = string.Empty;

        [Required(ErrorMessage = "CVV is required.")]
        [RegularExpression(@"^\d{3}$", ErrorMessage = "CVV must be 3 digits.")]
        public string CVV { get; set; } = string.Empty;

        [Required(ErrorMessage = "Cardholder name is required.")]
        [StringLength(100, ErrorMessage = "Cardholder name cannot exceed 100 characters.")]
        public string CardholderName { get; set; } = string.Empty;
    }
}
