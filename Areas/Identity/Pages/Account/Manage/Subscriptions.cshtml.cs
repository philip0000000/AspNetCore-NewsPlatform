using AFHP_NewsSite.Data;
using AFHP_NewsSite.Models;
using AFHP_NewsSite.Services.Payment;
using AFHP_NewsSite.Services.Supscription;
using AFHP_NewsSite.Services;
using AFHP_NewsSite.Services.SubscriptionActions;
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
        private readonly SubscriptionStatusService _subscriptionStatusService;
        private readonly PaymentProcessorHandler _paymentProcessorHandler;

        public SubscriptionModel(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            SubscriptionStatusService subscriptionStatusService,
            PaymentProcessorHandler paymentProcessorHandler)
        {
            _context = context;
            _userManager = userManager;
            _subscriptionStatusService = subscriptionStatusService;
            _paymentProcessorHandler = paymentProcessorHandler;
        }

        [TempData]
        public string StatusMessage { get; set; } = string.Empty;

        public List<Models.Subscription> Subscriptions { get; set; } = new List<Models.Subscription>();

        public bool CanSubscribe() => _subscriptionStatusService.CanSubscribe(Subscriptions);

        public bool CanCancel(Models.Subscription sub) => _subscriptionStatusService.CanCancel(sub);

        public bool CanRenew(Models.Subscription sub) => _subscriptionStatusService.CanRenew(sub);

        public async Task<IActionResult> OnGetAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return NotFound($"Unable to load user with ID {_userManager.GetUserId(User)}");

            Subscriptions = await _subscriptionStatusService.GetUserSubscriptions(user.Id);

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

            Subscriptions = await _subscriptionStatusService.GetUserSubscriptions(user.Id);
            if (Subscriptions.Count == 0 || Subscriptions[0].Payment.SubscriptionId != subscriptionId)
            {
                StatusMessage = $"Could not find subscription with ID {subscriptionId}";
                return Page();
            }

            var subscription = Subscriptions[0];
            if (!CanCancel(subscription))
                return Page();

            var currentPayment = subscription.Payment;
            var paymentService = _paymentProcessorHandler.GetPaymentManager(currentPayment.PaymentProcessor);
            
            try
            {
                var success = await paymentService.SetCancelAtPeriodEnd(currentPayment.SubscriptionId, true);

                if (success)
                {
                    // Update database
                    currentPayment.NextBillingUtc = null;
                    _context.Subscriptions.Update(subscription);
                    await _context.SaveChangesAsync();
                }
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

            Subscriptions = await _subscriptionStatusService.GetUserSubscriptions(user.Id);
            if (Subscriptions.Count == 0 || Subscriptions[0].Payment.SubscriptionId != subscriptionId)
            {
                StatusMessage = $"Could not find subscription with ID {subscriptionId}";
                return Page();
            }

            var subscription = Subscriptions[0];
            if (!CanRenew(subscription))
                return Page();

            var currentPayment = subscription.Payment;
            var paymentService = _paymentProcessorHandler.GetPaymentManager(currentPayment.PaymentProcessor);

            try
            {
                var success = await paymentService.SetCancelAtPeriodEnd(currentPayment.SubscriptionId, false);

                if (success)
                {
                    // Update database
                    currentPayment.NextBillingUtc = subscription.Payment.PaidUntilUtc; // This is ok for Stripe and Card
                    _context.Subscriptions.Update(subscription);
                    await _context.SaveChangesAsync();
                }
            }
            catch (Exception ex)
            {
                // _logger.LogError("Unexpected exception: {Message}", ex.Message);
                StatusMessage = $"Unexpected Error: {ex.Message}";
            }

            return Page();
        }       
    }
}
