using AFHP_NewsSite.Enums;

namespace AFHP_NewsSite.Services
{
    public class CardManager : IPaymentManager
    {
        public PaymentProcessor PaymentProcessor => PaymentProcessor.Card;

        public Task<bool> SetCancelAtPeriodEnd(string subscriptionId, bool cancel)
        {
            return Task.FromResult(true);
        }
    }
}
