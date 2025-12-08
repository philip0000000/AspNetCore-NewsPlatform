using AFHP_NewsSite.Enums;

namespace AFHP_NewsSite.Services.Payment
{
    public class PaymentProcessorHandler : IPaymentProcessorHandler
    {
        private readonly IEnumerable<IPaymentManager> _services;

        public PaymentProcessorHandler(IEnumerable<IPaymentManager> services)
        {
            _services = services;
        }

        public IPaymentManager GetPaymentManager(PaymentProcessor paymentProcessor)
        {
            var service = _services.FirstOrDefault(s => s.PaymentProcessor == paymentProcessor);
            if (service == null)
                throw new NotSupportedException(paymentProcessor.ToString());

            return service;
        }
    }
}
