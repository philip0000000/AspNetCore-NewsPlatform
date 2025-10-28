
using Stripe;
using Stripe.TestHelpers;
using static SubscriptionController;

namespace AFHP_NewsSite.Services
{
    public class StripeService
    {
        private readonly Stripe.SubscriptionService _subscriptionService;
        private readonly Stripe.CustomerService _customerService;
        private readonly PaymentMethodService _paymentMethodService;

        public StripeService()
        {
            _subscriptionService = new Stripe.SubscriptionService();
            _customerService = new Stripe.CustomerService();
            _paymentMethodService = new Stripe.PaymentMethodService();
        }

        public async Task SetCancelAtPeriodEnd(string subscriptionId, bool cancel)
        {
            var options = new SubscriptionUpdateOptions
            {
                CancelAtPeriodEnd = cancel
            };

            var subscription = await _subscriptionService.UpdateAsync(subscriptionId, options);
        }

        /////////////////////////////////////

        public async Task<string> CreateCustomer(CustomerCreateOptions customerOptions)
        {
            var customer = await _customerService.CreateAsync(customerOptions);

            return customer.Id;
        }

        public async Task<Subscription?> CreateSubscription(SubscriptionCreateOptions subscriptionOptions)
        {

            var subscription = await _subscriptionService.CreateAsync(subscriptionOptions);

            return subscription;
        }

        public async Task<Customer> UpdateCustomer(string customerId, CustomerUpdateOptions customerOptions)
        {
            var customer = await _customerService.UpdateAsync(customerId, customerOptions);

            return customer;
        }

        public async Task AttachPaymentMethod(string paymentMethodId, PaymentMethodAttachOptions attachOptions)
        {
            await _paymentMethodService.AttachAsync(paymentMethodId, attachOptions);
        }

        public async Task<StripeList<PaymentMethod>> GetPaymentMethods(PaymentMethodListOptions paymentListOptions)
        {
            return await _paymentMethodService.ListAsync(paymentListOptions);
        }

        public async Task DetachPaymentMethod(string paymentMethodId)
        {
            await _paymentMethodService.DetachAsync(paymentMethodId);
        }
    }
}
