using AFHP_NewsSite.Models;

namespace AFHP_NewsSite.ViewModels.Payment
{
    public class PaymentVM
    {
        public ApplicationUser User { get; set; }
        public string Type { get; set; } = string.Empty;
    }
}


