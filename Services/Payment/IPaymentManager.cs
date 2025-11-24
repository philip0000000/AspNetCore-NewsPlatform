using AFHP_NewsSite.Enums;

namespace AFHP_NewsSite.Services.Payment
{
    public interface IPaymentManager
    {
        PaymentProcessor PaymentProcessor { get; }
        Task<bool> SetCancelAtPeriodEnd(string subscriptionId, bool cancel);
        Task<bool> CancelAndRefund(string subscriptionId);
        Task<string?> GetCustomerPortalUrl(string customerId, string returnUrl);
        Task<bool> CreatePlan(string planName, int newPrice);
    }
}