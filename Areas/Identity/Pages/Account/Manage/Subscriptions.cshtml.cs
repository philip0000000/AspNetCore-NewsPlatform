using AFHP_NewsSite.Data;
using AFHP_NewsSite.Models;
using AFHP_NewsSite.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Stripe;

namespace AFHP_NewsSite.Areas.Identity.Pages.Account.Manage
{
    public class SubscriptionModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly PaymentProcessorHandler _paymentProcessorHandler;

        public SubscriptionModel(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            PaymentProcessorHandler paymentProcessorHandler)
        {
            _context = context;
            _userManager = userManager;
            _paymentProcessorHandler = paymentProcessorHandler;
        }

        [TempData]
        public string StatusMessage { get; set; } = string.Empty;

        public List<Models.Subscription> Subscriptions { get; set; } = new List<Models.Subscription>();

        public bool CanSubscribe()
        {
            if (Subscriptions.Count == 0)
                return true;

            var currentSubscription = Subscriptions[0];
            if (!currentSubscription.IsActive)
                return true;

            var payment = currentSubscription.Payment;

            // Cancelled and in Grace period (since it is still active)
            return payment.Cancelled && payment.Expired;
        }

        public bool CanCancel(Models.Subscription sub)
        {
            var payment = sub.Payment;

            // Not Cancelled and still in paid period (not expired)
            return sub.IsActive && sub.IsPaid && !payment.Cancelled && !payment.Expired;
        }

        public bool CanRenew(Models.Subscription sub)
        {
            var payment = sub.Payment;

            // Cancelled and still in paid period (not expired)
            return sub.IsActive && sub.IsPaid && payment.Cancelled && !payment.Expired;
        }

        public async Task<IActionResult> OnGetAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return NotFound($"Unable to load user with ID '{_userManager.GetUserId(User)}'");

            Subscriptions = await GetUserSubscriptions(user.Id);

            return Page();
        }

        public async Task<IActionResult> OnPostCancelAsync(string subscriptionId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                StatusMessage = $"Unable to load user with ID {_userManager.GetUserId(User)}";
                return Page();
            }

            Subscriptions = await GetUserSubscriptions(user.Id);
            if (Subscriptions.Count == 0 || Subscriptions[0].Payment.SubscriptionId != subscriptionId)
            {
                StatusMessage = $"Could not find subscription with ID {subscriptionId}";
                return Page();
            }

            var subscription = Subscriptions[0];
            var currentPayment = subscription.Payment;

            var paymentService = _paymentProcessorHandler.GetPaymentManager(currentPayment.PaymentProcessor);

            // Check if IsActive and NextBilling != null? or just leave it to the service to check?
            try
            {
                await paymentService.SetCancelAtPeriodEnd(currentPayment.SubscriptionId, true);

                // Update database
                currentPayment.NextBillingUtc = null;
                _context.Subscriptions.Update(subscription);
                await _context.SaveChangesAsync();
            }
            catch (StripeException ex)
            {
                var message = ex.StripeError?.Message ?? ex.Message;

                // _logger.LogError("StripeException: {Message}", message);
                StatusMessage = $"Stripe Error: {message}";
            }
            catch (Exception ex)
            {
                // _logger.LogError("Unexpected exception: {Message}", ex.Message);
                StatusMessage = $"Unexpected Error: {ex.Message}";
            }

            return Page();
        }

        public async Task<IActionResult> OnPostRenewAsync(string subscriptionId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                StatusMessage = $"Unable to load user with ID {_userManager.GetUserId(User)}";
                return Page();
            }

            Subscriptions = await GetUserSubscriptions(user.Id);
            if (Subscriptions.Count == 0 || Subscriptions[0].Payment.SubscriptionId != subscriptionId)
            {
                StatusMessage = $"Could not find subscription with ID {subscriptionId}";
                return Page();
            }

            var subscription = Subscriptions[0];
            var currentPayment = subscription.Payment;

            var paymentService = _paymentProcessorHandler.GetPaymentManager(currentPayment.PaymentProcessor);

            // Check if IsActive and NextBilling == null? or just leave it to the service to check?
            try
            {
                await paymentService.SetCancelAtPeriodEnd(currentPayment.SubscriptionId, false);

                // Update database
                currentPayment.NextBillingUtc = subscription.Payment.PaidUntilUtc; // This is ok for Stripe
                _context.Subscriptions.Update(subscription);
                await _context.SaveChangesAsync();
            }
            catch (StripeException ex)
            {
                var message = ex.StripeError?.Message ?? ex.Message;

                // _logger.LogError("StripeException: {Message}", message);
                StatusMessage = $"Stripe Error: {message}";
            }
            catch (Exception ex)
            {
                // _logger.LogError("Unexpected exception: {Message}", ex.Message);
                StatusMessage = $"Unexpected Error: {ex.Message}";
            }

            return Page();
        }

        private async Task<List<Models.Subscription>> GetUserSubscriptions(string id)
        {
            return await _context.Subscriptions
                .Where(s => s.UserId == id)
                .Include(s => s.SubscriptionType)
                .Include(s => s.Payment)
                .OrderByDescending(s => s.Created)
                .ToListAsync();
        }
    }
}
