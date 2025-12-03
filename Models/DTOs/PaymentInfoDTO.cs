using static SubscriptionController;

namespace AFHP_NewsSite.Models.DTOs
{
    public record PaymentInfoDTO
    {
        public required string paymentMethodId { get; set; }
        public required string plan { get; set; }
        public required AddressInfoDTO address { get; set; }
    }
}
