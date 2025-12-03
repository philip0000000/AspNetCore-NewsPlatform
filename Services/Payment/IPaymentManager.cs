using AFHP_NewsSite.Enums;

namespace AFHP_NewsSite.Services.Payment
{
    public interface IPaymentManager
    {
        PaymentProcessor PaymentProcessor { get; }
        Task<bool> SetCancelAtPeriodEndAsync(string subscriptionId, bool cancel);
        Task<bool> CancelAndRefundAsync(string subscriptionId);
        Task<string?> GetCustomerPortalUrlAsync(string customerId, string returnUrl);
        Task<bool> CreatePlanAsync(string planName, int newPrice);
    }
}