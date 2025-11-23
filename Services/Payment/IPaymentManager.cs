using AFHP_NewsSite.Enums;

namespace AFHP_NewsSite.Services.Payment
{
    public interface IPaymentManager
    {
        PaymentProcessor PaymentProcessor { get; }
        Task<bool> SetCancelAtPeriodEnd(string subscriptionId, bool cancel);
        Task<bool> Cancel(string subscriptionId); // Assumes this will refund
        Task<bool> CreatePlan(string planName, int newPrice);
    }
}