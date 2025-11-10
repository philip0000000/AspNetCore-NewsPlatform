using System.ComponentModel.DataAnnotations;

namespace AFHP_NewsSite.ViewModels.Subscription
{
    public class SubscriptionEditVM
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string TypeName { get; set; } = string.Empty;

        [Required]
        [StringLength(250)]
        public string Description { get; set; } = string.Empty;

        [Required]
        [Range(0, double.MaxValue)]
        public decimal Price { get; set; }

        public bool IsActive { get; set; } = true;
    }

}
