using AFHP_NewsSite.Models;
using System.ComponentModel.DataAnnotations;

namespace AFHP_NewsSite.ViewModels
{
    public class PaymentVM
    {
        public ApplicationUser User { get; set; }
        public string Type { get; set; } = string.Empty;

        public CardPaymentVM CardPaymentVM;
    }
}


