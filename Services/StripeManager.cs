using Stripe;
using Stripe.TestHelpers;

namespace AFHP_NewsSite.Services
{
    public class StripeManager : IPaymentManager
    {
        private readonly ILogger<SubscriptionController> _logger;

        private readonly StripeService _stripeService;

        public StripeManager(ILogger<SubscriptionController> logger)
        {
            _logger = logger;
            _stripeService = new StripeService();
        }

        // IPaymentManager
        public string ProcessorName => "Stripe";

        public async Task<bool> SetCancelAtPeriodEnd(string subscriptionId, bool cancel)
        {
            try
            {
                await _stripeService.SetCancelAtPeriodEnd(subscriptionId, cancel);
                return true;
            }
            catch (StripeException ex)
            {
                _logger.LogError("StripeException: {Message}", ex.StripeError?.Message ?? ex.Message);
                return false;
            }
        }

        /////////////////////////////////////////////

        public string GetPriceId(string plan)
        {
            return plan switch
            {
                "Basic FirstMonth" => "price_1SKelnHkcUBqNoASr1MRLXlB",
                "Basic" => "price_1SKeTiHkcUBqNoASBc2lZC6w",
                "Premium FirstMonth" => "price_1SKembHkcUBqNoASR3IRGTDW",
                "Premium" => "price_1SKecWHkcUBqNoASMayKP40O",
                "Premium Plus FirstMonth" => "price_1SKenXHkcUBqNoAS73pZoPA9",
                "Premium Plus" => "price_1SKedKHkcUBqNoASaEKiX4Md",
                _ => ""
            };
        }

        public async Task<string> CreateCustomer(CustomerCreateOptions customerOptions)
        {
            try
            {
                var customerId = await _stripeService.CreateCustomer(customerOptions);
                _logger.LogInformation("Created Stripe Customer with id {CustomerId}", customerId);

                return customerId;
            }
            catch (StripeException ex)
            {
                _logger.LogError("StripeException: {Message}", ex.StripeError?.Message ?? ex.Message);
                throw;
            }
        }

        public async Task<Subscription> CreateSubscription(SubscriptionCreateOptions subscriptionOptions)
        {
            try
            {
                var subscription = await _stripeService.CreateSubscription(subscriptionOptions);
                _logger.LogInformation("Created Stripe Subscription with id {SubscriptionId}", subscription.Id);

                return subscription;
            }
            catch (StripeException ex)
            {
                _logger.LogError("StripeException: {Message}", ex.StripeError?.Message ?? ex.Message);
                throw;
            }
        }

        public async Task<string?> UpdateCustomer(string customerId, CustomerUpdateOptions customerOptions)
        {
            try
            {
                var customer = await _stripeService.UpdateCustomer(customerId, customerOptions);
                _logger.LogInformation("Updated Stripe Customer with id {CustomerId}", customerId);

                return customer.Id;
            }
            catch (StripeException ex) when (ex.HttpStatusCode == System.Net.HttpStatusCode.NotFound)
            {
                // Customer not found
                _logger.LogError("StripeException: {Message}", ex.StripeError?.Message ?? ex.Message);
                return null;
            }
            catch (StripeException ex)
            {
                _logger.LogError("StripeException: {Message}", ex.StripeError?.Message ?? ex.Message);
                throw;
            }
        }
    }
}
