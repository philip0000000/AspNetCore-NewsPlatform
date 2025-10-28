using AFHP_NewsSite.Data;
using AFHP_NewsSite.Models;
using AFHP_NewsSite.ViewModels;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Stripe;
using System.Text.RegularExpressions;

public class SubscriptionController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IEmailSender _emailSender;
    private readonly ApplicationDbContext _context;
    private readonly ILogger<SubscriptionController> _logger;
    private readonly IAntiforgery _antiforgery;

    public SubscriptionController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager, 
        ILogger<SubscriptionController> logger,
        IEmailSender emailSender,
        IAntiforgery antiforgery)
    {
        _context = context;
        _userManager = userManager;
        _logger = logger;
        _emailSender = emailSender;
        _antiforgery = antiforgery;
    }

    public IActionResult Index()
    {
        return View();
    }

    public async Task<IActionResult> SubscriptionConfirmationEmail()
    {
        var user = await _userManager.GetUserAsync(User);
        var subject = "Subscription Confirmation";
        var htmlMessage = $@"
        <h3>Hi {user.UserName},</h2>
        <p>Thank you for subscribing to our service!</p>
        <p>You can now access your dashboard and enjoy your benefits.</p>
        <p>Best regards,<br/>The AFHP News Team</p>
        ";

        try
        {
            await _emailSender.SendEmailAsync(user.Email, subject, htmlMessage);
            _logger.LogInformation($"Confirmation email sent to {user.Email}");
        }
        catch (Exception ex)
        {
            _logger.LogError($"Email sending failed: {ex.Message}");
        }

        return View();
    }

    public async Task<IActionResult> Basic()
    {
        var tokens = _antiforgery.GetAndStoreTokens(HttpContext);
        ViewData["RequestVerificationToken"] = tokens.RequestToken;

        var viewName = await GetViewForUser("BasicLoggedIn", "Basic");
        return View(viewName);
    }

    public async Task<IActionResult> Premium()
    {
        var tokens = _antiforgery.GetAndStoreTokens(HttpContext);
        ViewData["RequestVerificationToken"] = tokens.RequestToken;

        var viewName = await GetViewForUser("PremiumLoggedIn", "Premium");
        return View(viewName);
    }

    public async Task<IActionResult> PremiumPlus()
    {
        var tokens = _antiforgery.GetAndStoreTokens(HttpContext);
        ViewData["RequestVerificationToken"] = tokens.RequestToken;

        var viewName = await GetViewForUser("PremiumPlusLoggedIn", "PremiumPlus");
        return View(viewName);
    }

    private async Task<string> GetViewForUser(string loggedInView, string defaultView)
    {
        if (!User.Identity.IsAuthenticated)
            return defaultView;

        var user = await _userManager.GetUserAsync(User); //Problem 
        var roles = await _userManager.GetRolesAsync(user);
        var hasSubscription = user?.HasSubscription ?? false; //HasSubscriptions == IsActive

        if (roles.Contains("Admin") || roles.Contains("Editor") || roles.Contains("Writer") || hasSubscription)
            return defaultView;

        return loggedInView;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([FromBody] PaymentInfo paymentInfo)
    {
        if (User?.Identity?.IsAuthenticated != true)
            return Json(new { success = false, message = "You must be logged in to subscribe!" });

        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return Json(new { success = false, message = "Can't find that user" });

        // TODO: If User is a first time subscriber: switch from Basic to BasicFirstMonth etc
        //  Must manually use "webhooks" to switch back after a month to Basic?
        //  What happens if User upgrades or downgrades?

        var priceId = paymentInfo.plan switch
        {
            "Basic FirstMonth" => "price_1SKelnHkcUBqNoASr1MRLXlB",
            "Basic" => "price_1SKeTiHkcUBqNoASBc2lZC6w",
            "Premium FirstMonth" => "price_1SKembHkcUBqNoASR3IRGTDW",
            "Premium" => "price_1SKecWHkcUBqNoASMayKP40O",
            "Premium Plus FirstMonth" => "price_1SKenXHkcUBqNoAS73pZoPA9",
            "Premium Plus" => "price_1SKedKHkcUBqNoASaEKiX4Md",
            _ => ""
        };

        // Stripe Customer options
        var customerOptions = new CustomerCreateOptions
        {
            PaymentMethod = paymentInfo.paymentMethodId,
            InvoiceSettings = new CustomerInvoiceSettingsOptions
            {
                DefaultPaymentMethod = paymentInfo.paymentMethodId
            },

            Email = user.Email,
            Name = $"{user.FirstName} {user.LastName}",
            Address = new AddressOptions
            {
                Line1 = paymentInfo.address.line1,
                City = paymentInfo.address.city,
                PostalCode = paymentInfo.address.postalCode,
                Country = paymentInfo.address.country,
            }
        };

        var customerService = new Stripe.CustomerService();
        try
        {
            // TODO: If Stripe Customer already exists use customer.Id from database? But address could have changed...

            var customer = await customerService.CreateAsync(customerOptions);

            _logger.LogInformation("Created Stripe Customer with id {CustomerId}", customer.Id);

            var subscriptionOptions = new SubscriptionCreateOptions
            {
                Customer = customer.Id,
                Items = new List<SubscriptionItemOptions> {
                new SubscriptionItemOptions { Price = priceId }
            },
                DefaultPaymentMethod = paymentInfo.paymentMethodId,
                Expand = new List<string> { "latest_invoice.payment_intent" }
            };

            var subscriptionService = new SubscriptionService();
            var subscription = await subscriptionService.CreateAsync(subscriptionOptions);

            _logger.LogInformation("Created Stripe Subscription with id {SubscriptionId}", subscription.Id);

            // TODO: Store customer.Id & subscription.Id and associate them with ApplicationUser.Id

            return Json(new { success = true });
        }
        catch (StripeException ex)
        {
            var message = ex.StripeError?.Message ?? ex.Message;

            _logger.LogError("StripeException: {Message}", message);

            return Json(new
            {
                success = false,
                message = $"Stripe error: {message}"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError("Payment exception: {Message}", ex.Message);

            return Json(new
            {
                success = false,
                message = $"Unexpected error: {ex.Message}"
            });
        }
    }

    public record PaymentInfo
    {
        public required string paymentMethodId { get; set; }
        public required string plan { get; set; }
        public required AddressInfo address { get; set; }
    }

    public record AddressInfo
    {
        public string? line1 { get; set; }
        public string? city { get; set; }
        public string? postalCode { get; set; }
        public string? country { get; set; }
    }
}

// TODO Update customer address, if User has Stripe customer.Id? else Create customer
// var updateOptions = new CustomerUpdateOptions
//{
//    Address = new AddressOptions
//    {
//        Line1 = paymentInfo.address.line1,
//        City = paymentInfo.address.city,
//        PostalCode = paymentInfo.address.postalCode,
//        Country = paymentInfo.address.country
//    },
//    Name = $"{user.FirstName} {user.LastName}",
//    Email = user.Email
//};
//await customerService.UpdateAsync(user.StripeCustomerId, updateOptions);

//public async Task<IActionResult> MySubscriptions()
//{
//    var user = await _userManager.GetUserAsync(User);
//    var subscription = _context.Subscriptions
//        .Include(s => s.SubscriptionType)
//        .FirstOrDefault(s => s.UserId == user.Id);
//    return View(subscription);
//}
