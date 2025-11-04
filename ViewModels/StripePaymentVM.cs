using AFHP_NewsSite.Models;

namespace AFHP_NewsSite.ViewModels
{
    public class StripePaymentVM
    {
        public ApplicationUser User { get; set; }
        public string Type { get; set; } = string.Empty;
    }
}
