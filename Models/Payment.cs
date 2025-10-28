using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AFHP_NewsSite.Models
{
    public class Payment
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string ProcessorName { get; set; } = string.Empty; //  Card, Stripe, PayPal etc

        [StringLength(255)]
        public string CustomerId { get; set; } = string.Empty;

        [StringLength(255)]
        public string SubscriptionId { get; set; } = string.Empty;

        [StringLength(255)]
        public string PriceId { get; set; } = string.Empty;

        public DateTime PaidUntilUtc { get; set; }

        public DateTime? NextBillingUtc { get; set; }

        [NotMapped]
        public bool Expired => DateTime.UtcNow > PaidUntilUtc;
        [NotMapped]
        public bool Cancelled => NextBillingUtc == null;
    }
}
