using System.ComponentModel.DataAnnotations;

namespace AFHP_NewsSite.Models
{
    public class Subscription
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public decimal Price { get; set; }

        [Required]
        public DateTime Created { get; set; } = DateTime.UtcNow;

        [Required]
        public DateTime Expires { get; set; }

        [Required]
        public int SubscriptionTypeId { get; set; }

        [Required]
        public string UserId { get; set; } // FK to Identity user (string)

        public virtual ApplicationUser User { get; set; } = null!;

        public virtual SubscriptionType SubscriptionType { get; set; }

        [Required]
        public bool IsPayed { get; set; }

        [Required]
        public bool IsActive { get; set; }

    }
}
