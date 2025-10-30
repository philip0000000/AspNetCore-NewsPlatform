using AFHP_NewsSite.Enums;

namespace AFHP_NewsSite.Services
{
    public interface IPaymentManager
    {
        PaymentProcessor PaymentProcessor { get; }
        Task<bool> SetCancelAtPeriodEnd(string subscriptionId, bool cancel);
    }
}