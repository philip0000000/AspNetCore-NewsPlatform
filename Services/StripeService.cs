
using Stripe;
using Stripe.TestHelpers;

namespace AFHP_NewsSite.Services
{
    public class StripeService
    {
        private readonly Stripe.SubscriptionService _subscriptionService;
        private readonly Stripe.CustomerService _customerService;

        public StripeService()
        {
            _subscriptionService = new Stripe.SubscriptionService();
            _customerService = new Stripe.CustomerService();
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
    }
}
