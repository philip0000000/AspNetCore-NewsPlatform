using AFHP_NewsSite.Enums;

namespace AFHP_NewsSite.Services.Payment
{
    public class CardManager : IPaymentManager
    {
        public PaymentProcessor PaymentProcessor => PaymentProcessor.Card;
        
        public Task<bool> SetCancelAtPeriodEndAsync(string subscriptionId, bool cancel)
        {
            return Task.FromResult(true);
        }

        public Task<bool> CancelAndRefundAsync(string subscriptionId)
        {
            return Task.FromResult(true);
        }

        public Task<string?> GetCustomerPortalUrlAsync(string customerId, string returnUrl)
        {
            return Task.FromResult<string?>(null);
        }

        public Task<bool> CreatePlanAsync(string planName, int newPrice)
        {
            return Task.FromResult(true);
        }
    }
}
