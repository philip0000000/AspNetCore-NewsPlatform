using AFHP_NewsSite.Enums;
using AFHP_NewsSite.Models;
using Stripe;

namespace AFHP_NewsSite.Services.Payment
{
    public class StripeManager : IPaymentManager
    {
        private readonly ILogger<StripeManager> _logger;

        private readonly StripeService _stripeService;

        public StripeManager(ILogger<StripeManager> logger)
        {
            _logger = logger;
            _stripeService = new StripeService();
        }

        // IPaymentManager

        public PaymentProcessor PaymentProcessor => PaymentProcessor.Stripe;

        public async Task<bool> SetCancelAtPeriodEnd(string subscriptionId, bool cancel)
        {
            try
            {
                var cancelOptions = new SubscriptionUpdateOptions
                {
                    CancelAtPeriodEnd = cancel
                };

                await _stripeService.SetCancelAtPeriodEnd(subscriptionId, cancelOptions);
                return true;
            }
            catch (StripeException ex)
            {
                _logger.LogError("StripeException: {Message}", ex.StripeError?.Message ?? ex.Message);
                return false;
            }
        }

        public async Task<bool> CancelAndRefund(string subscriptionId)
        {
            try
            {
                await _stripeService.Cancel(subscriptionId);
                return true;
            }
            catch (StripeException ex)
            {
                _logger.LogError("StripeException: {Message}", ex.StripeError?.Message ?? ex.Message);
                return false;
            }
        }

        public async Task<string?> GetCustomerPortalUrl(string customerId, string returnUrl)
        {
            try
            {
                var portalUrl = await _stripeService.GetCustomerPortalUrl(customerId, returnUrl);
                return portalUrl;
            }
            catch (StripeException ex)
            {
                _logger.LogError("StripeException: {Message}", ex.StripeError?.Message ?? ex.Message);
                return null;
            }
        }
        public async Task<bool> CreatePlan(string planName, int newPrice)
        {
            try
            {
                await _stripeService.CreatePlan(planName, newPrice);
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

        public async Task<Stripe.Subscription> CreateSubscription(SubscriptionCreateOptions subscriptionOptions)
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
                var paymentMethodId = customerOptions.InvoiceSettings.DefaultPaymentMethod;

                // Extra step needed to attach Payment Method to Customer
                // TODO: Maybe there is a better way to update CC info
                var attachOptions = new PaymentMethodAttachOptions
                {
                    Customer = customerId
                };

                await _stripeService.AttachPaymentMethod(paymentMethodId, attachOptions);

                var customer = await _stripeService.UpdateCustomer(customerId, customerOptions);
                _logger.LogInformation("Updated Stripe Customer with id {CustomerId}", customerId);

                // Extra step to delete old payment methods
                // Maybe not really necessary
                var existingMethods = await _stripeService.GetPaymentMethods(new PaymentMethodListOptions
                {
                    Customer = customerId,
                    Type = "card"
                });
                foreach (var method in existingMethods)
                {
                    if (method.Id != paymentMethodId)
                        await _stripeService.DetachPaymentMethod(method.Id);
                }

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
