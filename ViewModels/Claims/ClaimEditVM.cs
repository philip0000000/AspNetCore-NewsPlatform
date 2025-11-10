using System.ComponentModel.DataAnnotations;

namespace ASPNETCoreIdentityDemo.ViewModels.Claims
{
    public class ClaimEditVM
    {
        [Required(ErrorMessage = "Id is required.")]
        public Guid Id { get; set; }

        [Display(Name = "Claim Type")]
        [Required(ErrorMessage = "Claim Type is required.")]
        [RegularExpression("^(Permission|Subscription)$",
        ErrorMessage = "Claim Type must be either 'Permission' or 'Subscription'.")]
        public string ClaimType { get; set; } = "Permission";

        [Display(Name = "Claim Value")]
        [Required(ErrorMessage = "Claim Value is required.")]
        [StringLength(200, ErrorMessage = "Claim Value cannot exceed {1} characters.")]
        public string ClaimValue { get; set; } = null!;

        [Display(Name = "Assign To")]
        [Required(ErrorMessage = "Please choose where to assign this claim (User, Role, Both, or Subscription).")]
        [StringLength(64, ErrorMessage = "Assign To cannot exceed {1} characters.")]
        [RegularExpression("^(User|Role|Both|Subscription)$", ErrorMessage = "Assign To must be one of: User, Role, Both, Subscription.")]
        public string Category { get; set; } = null!;

        [Display(Name = "Description")]
        [StringLength(500, ErrorMessage = "Description cannot exceed {1} characters.")]
        public string? Description { get; set; }

        [Display(Name = "Subscription Type")]
        [StringLength(100, ErrorMessage = "Subscription Type cannot exceed {1} characters.")]
        [RegularExpression("^(Free|Basic|BasicDiscount|Premium|Premium Plus)?$", ErrorMessage = "Subscription Type must be one of: Free, Basic, BasicDiscount, Premium, PremiumPlus.")]
        public string? SubscriptionType { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; }
    }
}
