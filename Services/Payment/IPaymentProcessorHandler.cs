using AFHP_NewsSite.Enums;

namespace AFHP_NewsSite.Services.Payment
{
    public interface IPaymentProcessorHandler
    {
        IPaymentManager GetPaymentManager(PaymentProcessor paymentProcessor);
    }
}
