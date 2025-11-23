using AFHP_NewsSite.Enums;

namespace AFHP_NewsSite.Services.Payment
{
    public class CardManager : IPaymentManager
    {
        public PaymentProcessor PaymentProcessor => PaymentProcessor.Card;
        
        public Task<bool> SetCancelAtPeriodEnd(string subscriptionId, bool cancel)
        {
            return Task.FromResult(true);
        }

        public Task<bool> CancelAndRefund(string subscriptionId)
        {
            return Task.FromResult(true);
        }

        public Task<bool> CreatePlan(string planName, int newPrice)
        {
            return Task.FromResult(true);
        }
    }
}
