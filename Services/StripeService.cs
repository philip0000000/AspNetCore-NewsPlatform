
using Stripe;

namespace AFHP_NewsSite.Services
{
    public class StripeService
    {
        private readonly Stripe.SubscriptionService _subscriptionService;
        private readonly Stripe.CustomerService _customerService;
        private readonly Stripe.PaymentMethodService _paymentMethodService;
        private readonly Stripe.PriceService _priceService;
        private readonly Stripe.ProductService _productService;

        public StripeService()
        {
            _subscriptionService = new Stripe.SubscriptionService();
            _customerService = new Stripe.CustomerService();
            _paymentMethodService = new Stripe.PaymentMethodService();
            _priceService = new Stripe.PriceService();
            _productService = new Stripe.ProductService();
        }

        public async Task SetCancelAtPeriodEnd(string subscriptionId, SubscriptionUpdateOptions cancelOptions)
        {
            var subscription = await _subscriptionService.UpdateAsync(subscriptionId, cancelOptions);
        }

        // Will cancel and refund
        // TODO: Test that refund works
        public async Task Cancel(string subscriptionId)
        {
            // Prorates (gives credit)
            var cancelOptions = new SubscriptionCancelOptions
            {
                Prorate = true,
                InvoiceNow = true,
            };
            var subscription = await _subscriptionService.CancelAsync(subscriptionId, cancelOptions);

            // Get customer balance (negative = credit owed)
            var customer = await _customerService.GetAsync(subscription.CustomerId);
            if (customer.Balance >= 0)
                return; // No refund needed

            // To refund we need the PaymentIntentId
            var invoice = await new InvoiceService().GetAsync(subscription.LatestInvoiceId);
            var intents = await new PaymentIntentService().ListAsync(new PaymentIntentListOptions
            {
                Customer = customer.Id,
                Limit = 5
            });
            var paymentIntentId = intents.Data.FirstOrDefault(pi => pi.Id == invoice.Id && pi.Status == "succeeded")?.Id;

            if (string.IsNullOrEmpty(paymentIntentId))
                return; // Nothing to refund

            var refundOptions = new RefundCreateOptions
            {
                PaymentIntent = paymentIntentId,
                Amount = Math.Abs(customer.Balance),
                Reason = "requested_by_customer"
            };
            var refund = await new RefundService().CreateAsync(refundOptions);
        }

        // Create new Plan with price
        public async Task<string> CreatePlan(string planName, int newPrice)
        {
            var productOptions = new ProductCreateOptions
            {
                Name = planName
            };
            var product = await _productService.CreateAsync(productOptions);

            var priceOptions = new PriceCreateOptions
            {
                UnitAmount = newPrice*100,
                Currency = "sek",
                Recurring = new PriceRecurringOptions
                {
                    Interval = "month"
                },
                Product = product.Id
            };
            var price = await _priceService.CreateAsync(priceOptions);

            return price.Id;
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
