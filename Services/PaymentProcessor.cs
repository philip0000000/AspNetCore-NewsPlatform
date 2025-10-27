namespace AFHP_NewsSite.Services
{
    public class PaymentProcessor
    {
        private readonly IEnumerable<IPaymentManager> _services;

        public PaymentProcessor(IEnumerable<IPaymentManager> services)
        {
            _services = services;
        }

        public IPaymentManager GetPaymentManager(string name)
        {
            var service = _services.FirstOrDefault(s => s.ProcessorName == name);
            if (service == null)
                throw new NotSupportedException(name);

            return service;
        }
    }
}
