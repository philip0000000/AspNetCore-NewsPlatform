using AFHP_NewsSite.Models;
using AFHP_NewsSite.Repository;
using AFHP_NewsSite.Services.Payment;
using AFHP_NewsSite.Services.SubscriptionActions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AFHP_NewsSite.Areas.Identity.Pages.Account.Manage
{
    public class SubscriptionModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<SubscriptionModel> _logger;
        private readonly IEmailSender _emailSender;
        private readonly ISubscriptionRepository _subscriptionRepository;
        private readonly ISubscriptionStatusService _subscriptionStatusService;
        private readonly IPaymentProcessorHandler _paymentProcessorHandler;

        public SubscriptionModel(
            UserManager<ApplicationUser> userManager,
            ILogger<SubscriptionModel> logger,
            IEmailSender emailSender,
            ISubscriptionRepository subscriptionRepository,
            ISubscriptionStatusService subscriptionStatusService,
            IPaymentProcessorHandler paymentProcessorHandler)
        {
            _userManager = userManager;
            _logger = logger;
            _emailSender = emailSender;
            _subscriptionRepository = subscriptionRepository;
            _subscriptionStatusService = subscriptionStatusService;
            _paymentProcessorHandler = paymentProcessorHandler;
        }

        [TempData]
        public string StatusMessage { get; set; } = string.Empty;

        public List<Subscription> Subscriptions { get; set; } = new List<Subscription>();

        public string? CustomerPortalUrl { get; set; } = null;

        public bool CanSubscribe() => _subscriptionStatusService.CanSubscribe(Subscriptions);

        public bool CanCancel(Subscription sub) => _subscriptionStatusService.CanCancel(sub);

        public bool CanRenew(Subscription sub) => _subscriptionStatusService.CanRenew(sub);

        public async Task<IActionResult> OnGetAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return NotFound($"Unable to load user with ID {_userManager.GetUserId(User)}");

            Subscriptions = await _subscriptionStatusService.GetUserSubscriptionsAsync(user.Id);

            if (Subscriptions.Count > 0)
            {
                var subscription = Subscriptions[0];
                var currentPayment = subscription.Payment;
                var paymentService = _paymentProcessorHandler.GetPaymentManager(currentPayment.PaymentProcessor);

                var portalUrl = await paymentService.GetCustomerPortalUrlAsync(currentPayment.CustomerId, GetReturnUrl());
                CustomerPortalUrl = portalUrl;
            }

            return Page();
        }

        private string GetReturnUrl()
        {
            var request = HttpContext.Request;
            var baseUrl = $"{request.Scheme}://{request.Host.Value}";
            var returnUrl = $"{baseUrl}/Identity/Account/Manage/Subscriptions";

            return returnUrl;
        }

        public async Task<IActionResult> OnPostCancelAsync(string subscriptionId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                StatusMessage = $"Unable to load user with ID {_userManager.GetUserId(User)}";
                return Page();
            }

            Subscriptions = await _subscriptionStatusService.GetUserSubscriptionsAsync(user.Id);
            if (Subscriptions.Count == 0 || Subscriptions[0].Payment.SubscriptionId != subscriptionId)
            {
                StatusMessage = $"Could not find subscription with ID {subscriptionId}";
                return Page();
            }

            var subscription = Subscriptions[0];
            var currentPayment = subscription.Payment;
            var paymentService = _paymentProcessorHandler.GetPaymentManager(currentPayment.PaymentProcessor);

            CustomerPortalUrl = await paymentService.GetCustomerPortalUrlAsync(currentPayment.CustomerId, GetReturnUrl());

            if (!CanCancel(subscription))
                return Page();
            
            try
            {
                var success = await paymentService.SetCancelAtPeriodEndAsync(currentPayment.SubscriptionId, true);

                if (success)
                {
                    // Update database
                    currentPayment.NextBillingUtc = null;
                    await _subscriptionRepository.UpdateAsync(subscription);

                    var name = $"{user.FirstName} {user.LastName}";
                    await _emailSender.SendEmailAsync(user.Email, "Cancelled AFHP News Subscription",
    $@"
        <div style='text-align:center; margin-bottom:20px;'>
            <a href='https://afhpnewssite.azurewebsites.net/'>
                <img src='https://afhpnewssite.azurewebsites.net/context/images/screenshot%202025-10-15%20103611.png' 
                     alt='AFHP News Logo' 
                     style='max-width:150px; height:auto;' />
            </a>
        </div>

        <h2 style='color:#0078d4; text-align:center;'>Cancelled Subscription</h2>
        <p style='font-family:Segoe UI, Arial, sans-serif; font-size:14px; color:#333;'>
            Hi <strong>{name}</strong>,
        </p>
        <p style='font-family:Segoe UI, Arial, sans-serif; font-size:14px; color:#333;'>
            This is a confirmation that you cancelled your {subscription.SubscriptionType.TypeName} subscription to AFHP News.<br>
            You can still access subscription only content until {subscription.Expires.ToString("yyyy-MM-dd HH:mm")} UTC. <br>
            If you change your mind, you can renew your subscription before that date. <br>
            If it has already expired, you can easily start a new one anytime.
        </p>

        <p style='margin-top:20px;'><strong><em>Best regards,<br/>The AFHP News Team</em></strong></p>
    ");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError("Unexpected exception: {Message}", ex.Message);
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

            Subscriptions = await _subscriptionStatusService.GetUserSubscriptionsAsync(user.Id);
            if (Subscriptions.Count == 0 || Subscriptions[0].Payment.SubscriptionId != subscriptionId)
            {
                StatusMessage = $"Could not find subscription with ID {subscriptionId}";
                return Page();
            }

            var subscription = Subscriptions[0];
            var currentPayment = subscription.Payment;
            var paymentService = _paymentProcessorHandler.GetPaymentManager(currentPayment.PaymentProcessor);

            CustomerPortalUrl = await paymentService.GetCustomerPortalUrlAsync(currentPayment.CustomerId, GetReturnUrl());

            if (!CanRenew(subscription))
                return Page();

            try
            {
                var success = await paymentService.SetCancelAtPeriodEndAsync(currentPayment.SubscriptionId, false);

                if (success)
                {
                    // Update database
                    currentPayment.NextBillingUtc = subscription.Payment.PaidUntilUtc; // This is ok for Stripe and Card
                    await _subscriptionRepository.UpdateAsync(subscription);

                    var name = $"{user.FirstName} {user.LastName}";
                    await _emailSender.SendEmailAsync(user.Email, "AFHP News Subscription",
    $@"
        <div style='text-align:center; margin-bottom:20px;'>
            <a href='https://afhpnewssite.azurewebsites.net/'>
                <img src='https://afhpnewssite.azurewebsites.net/context/images/screenshot%202025-10-15%20103611.png' 
                     alt='AFHP News Logo' 
                     style='max-width:150px; height:auto;' />
            </a>
        </div>

        <h2 style='color:#0078d4; text-align:center;'>Continue Subscription</h2>
        <p style='font-family:Segoe UI, Arial, sans-serif; font-size:14px; color:#333;'>
            Hi <strong>{name}</strong>,
        </p>
        <p style='font-family:Segoe UI, Arial, sans-serif; font-size:14px; color:#333;'>
            This is a confirmation that you decided to continue your {subscription.SubscriptionType.TypeName} subscription to AFHP News.<br>
            Thank you for choosing AFHP News as a source for reliable high-quality news.
        </p>

        <p style='margin-top:20px;'><strong><em>Best regards,<br/>The AFHP News Team</em></strong></p>
    ");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError("Unexpected exception: {Message}", ex.Message);
                StatusMessage = $"Unexpected Error: {ex.Message}";
            }

            return Page();
        }       
    }
}
