using AFHP_NewsSite.Data;
using AFHP_NewsSite.Models;
using Azure.Core;
using Microsoft.AspNetCore.Authorization;
using AFHP_NewsSite.Models;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Stripe;
using Microsoft.EntityFrameworkCore;

public class SubscriptionController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IEmailSender _emailSender;
    private readonly ApplicationDbContext _context;
    private readonly ILogger<SubscriptionController> _logger;
    private readonly IAntiforgery _antiforgery;

    public SubscriptionController(UserManager<ApplicationUser> userManager, 
        IEmailSender emailSender, ApplicationDbContext context, ILogger<SubscriptionController> logger)
    public SubscriptionController(
        UserManager<ApplicationUser> userManager,
        IAntiforgery antiforgery)
    {
        _userManager = userManager;
        _emailSender = emailSender;
        _context = context;
        _logger = logger;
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



    public async Task<IActionResult> Free()
    {
        var viewName = await GetViewForUser("FreeLoggedIn", "Free");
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
        var viewName = await GetViewForUser("PremiumPlusLoggedIn", "PremiumPlus");
        return View(viewName);
    }

    private async Task<string> GetViewForUser(string loggedInView, string defaultView)
    {
        if (!User.Identity.IsAuthenticated)
            return defaultView;

        var user = await _userManager.GetUserAsync(User);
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
        if (!User.Identity.IsAuthenticated)
            return Json(new { success = false, message = "You must be logged in to subscribe" });

        var user = await _userManager.GetUserAsync(User);

        // TODO: If User is a first time subscriber: switch from Basic to BasicFirstMonth etc
        //  Must manually use "webhooks" to switch back after a month to Basic etc?

        var priceId = paymentInfo.plan switch
        {
            "BasicFirstMonth" => "price_1SKelnHkcUBqNoASr1MRLXlB",
            "Basic" => "price_1SKeTiHkcUBqNoASBc2lZC6w",
            "PremiumFirstMonth" => "price_1SKembHkcUBqNoASR3IRGTDW",
            "Premium" => "price_1SKecWHkcUBqNoASMayKP40O",
            "PremiumPlusFirstMonth" => "price_1SKenXHkcUBqNoAS73pZoPA9",
            "PremiumPlus" => "price_1SKedKHkcUBqNoASaEKiX4Md",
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

            // TODO: Store customer.Id & subscription.Id

            return Json(new { success = true });
        }
        catch (StripeException ex)
        {
            return Json(new
            {
                success = false,
                message = $"Stripe error: {ex.StripeError?.Message ?? ex.Message}"
            });
        }
        catch (Exception ex)
        {
            return Json(new
            {
                success = false,
                message = $"Unexpected error: {ex.Message}"
            });
        }
    }

    public record PaymentInfo
    {
        public string paymentMethodId { get; set; }
        public string plan { get; set; }
        public AddressInfo address { get; set; }
    }

    public record AddressInfo
    {
        public string line1 { get; set; } = string.Empty;
        public string city { get; set; } = string.Empty;
        public string postalCode { get; set; } = string.Empty;
        public string country { get; set; } = string.Empty;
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





}
