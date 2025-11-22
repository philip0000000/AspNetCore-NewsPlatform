using AFHP_NewsSite.Data;
using AFHP_NewsSite.Enums;
using AFHP_NewsSite.Models;
using AFHP_NewsSite.Services;
using AFHP_NewsSite.Services.SubscriptionActions;
using AFHP_NewsSite.ViewModels;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Stripe;
using System;
using System.Globalization;
using System.Security.Claims;
using static SubscriptionController;

public class SubscriptionController : Controller
{
    private const int GRACE_PERIOD = 3; // TODO: 3 Days

    private readonly UserManager<ApplicationUser> _userManager;

    private readonly IEmailSender _emailSender;
    private readonly ApplicationDbContext _context;
    private readonly ILogger<SubscriptionController> _logger;
    private readonly IAntiforgery _antiforgery;
    private readonly SubscriptionStatusService _subscriptionStatusService;
    private readonly PaymentProcessorHandler _paymentProcessorHandler;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ISubscriptionService _subscriptionService;


    public SubscriptionController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        ILogger<SubscriptionController> logger,
        IEmailSender emailSender,
        IAntiforgery antiforgery,
        SubscriptionStatusService subscriptionStatusService,
        PaymentProcessorHandler paymentProcessorHandler,
        SignInManager<ApplicationUser> signInManager,
        ISubscriptionService subscriptionService
      )

                
    {
        _context = context;
        _userManager = userManager;
        _logger = logger;
        _emailSender = emailSender;
        _antiforgery = antiforgery;
        _subscriptionStatusService = subscriptionStatusService;
        _paymentProcessorHandler = paymentProcessorHandler;
        _signInManager = signInManager;
        _subscriptionService = subscriptionService;


    }
    //Displays Subscription Options
    public IActionResult Index()
    {
        return View();
    }

    public IActionResult SubscriptionConfirmationEmail()
    {
        return View();
    }


    //TO DO: Cancel Subscription
    //[HttpPost]
    //[ValidateAntiForgeryToken]
    //public async Task<IActionResult> Cancel()
    //{
    //    var user = await _userManager.GetUserAsync(User);
    //    if (user == null)
    //    {
    //        return RedirectToAction("Login", "Account", new { area = "Identity" });
    //    }

    //    var result = await _subscriptionService.RemoveSubscriptionFromUserAsync(user.Id);

    //    if (result.Success)
    //    {
    //        TempData["Success"] = result.Message;
    //        return RedirectToAction("Index", "Home");
    //    }

    //    TempData["Error"] = result.Message;
    //    return RedirectToAction("Index", "Home");
    //}


    private async Task<bool> SendEmail(ApplicationUser user)
    {
        var subject = "Subscription Confirmation";

        // ✅ Shared logo block
        var logo = @"<div style=""text-align:center; margin-bottom:20px;"">
                    <a href=""https://afhpnewssite.azurewebsites.net/"">
                        <img src=""https://afhpnewssite.azurewebsites.net/context/images/screenshot%202025-10-15%20103611.png"" 
                             alt=""AFHP News Logo"" 
                             style=""max-width:150px; height:auto;"" />
                    </a>
                 </div>";

        // ✅ Styled HTML message
        var htmlMessage = $@"
        {logo}
        <h2 style='color:#0078d4; text-align:center;'>🎉 Subscription Confirmed</h2>
        <p style='font-family:Segoe UI, Arial, sans-serif; font-size:14px; color:#333;'>
            Hi <strong>{user.UserName}</strong>,
        </p>
        <p style='font-family:Segoe UI, Arial, sans-serif; font-size:14px; color:#333;'>
            Thank you for subscribing to our service! You can now access your dashboard and enjoy your benefits.
        </p>
        <p style='font-family:Segoe UI, Arial, sans-serif; font-size:14px; color:#333;'>
            Visit your dashboard here: 
            <a href='https://afhpnewssite.azurewebsites.net/User/Welcome' style='color:#00c380;'>Go to Dashboard</a>
        </p>
        <p style='margin-top:20px;'><strong><em>Warm regards,<br/>The AFHP News Team</em></strong></p>
    ";

        try
        {
            await _emailSender.SendEmailAsync(user.Email, subject, htmlMessage);
            _logger.LogInformation($"Confirmation email sent to {user.Email}");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError($"Email sending failed: {ex.Message}");
            return false;
        }
    }

    public async Task<IActionResult> Basic()
    {
        var tokens = _antiforgery.GetAndStoreTokens(HttpContext);
        ViewData["RequestVerificationToken"] = tokens.RequestToken;

        // Show BasicLoggedIn if user is authenticated OR has Basic subscription
        if ((User?.Identity?.IsAuthenticated ?? false) || User.HasClaim("Subscription", "Basic"))
        {
            return View("BasicLoggedIn");
        }

        return View("Basic");
    }

    public async Task<IActionResult> Premium()
    {
        var tokens = _antiforgery.GetAndStoreTokens(HttpContext);
        ViewData["RequestVerificationToken"] = tokens.RequestToken;

        // Show PremiumLoggedIn if user is logged in OR has Premium subscription
        if ((User?.Identity?.IsAuthenticated ?? false) || User.HasClaim("Subscription", "Premium"))
        {
            return View("PremiumLoggedIn");
        }

        // Default: anonymous visitor → show public Premium view
        return View("Premium");
    }  
    public async Task<IActionResult> PremiumPlus()
    {
        var tokens = _antiforgery.GetAndStoreTokens(HttpContext);
        ViewData["RequestVerificationToken"] = tokens.RequestToken;

        // Show PremiumPlusLoggedIn if user is logged in OR has PremiumPlus subscription
        if ((User?.Identity?.IsAuthenticated ?? false) || User.HasClaim("Subscription", "Premium Plus"))
        {
            return View("PremiumPlusLoggedIn");
        }

        // Default: anonymous visitor → show public PremiumPlus view
        return View("Premium Plus");
    }


    private async Task<string> GetViewForUser(string loggedInView, string defaultView)
    {
        if (User?.Identity?.IsAuthenticated != true)
            return defaultView;

        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return defaultView;

        var canSubscribe = await _subscriptionStatusService.CanSubscribe(user.Id);
        var roles = await _userManager.GetRolesAsync(user);
        var isPrivilegedUser = roles.Contains("Admin") || roles.Contains("Editor") || roles.Contains("Writer");

        if (isPrivilegedUser || !canSubscribe)
            return defaultView;

        return loggedInView;
    }

    //OLD METHOD WITHOUT ROLE ASSIGNMENT
    //[HttpPost]
    //[ValidateAntiForgeryToken]
    //public async Task<IActionResult> CreateCardSubscription(CardPaymentVM cardPaymentVM)
    //{
    //    if (User?.Identity?.IsAuthenticated != true) {
    //        ModelState.AddModelError(string.Empty, "You must be logged in to subscribe!");
    //        return PartialView("_CardPaymentForm", cardPaymentVM);
    //    }

    //    var user = await _userManager.GetUserAsync(User);
    //    if (user == null) {
    //        ModelState.AddModelError(string.Empty, "Could not find User");
    //        return PartialView("_CardPaymentForm", cardPaymentVM);
    //    }

    //    if (!await _subscriptionStatusService.CanSubscribe(user.Id)) {
    //        ModelState.AddModelError(string.Empty, "Cannot subscribe, check if you already have a subscription");
    //        return PartialView("_CardPaymentForm", cardPaymentVM);
    //    }

    //    if (!ModelState.IsValid)
    //    {
    //        ModelState.AddModelError(string.Empty, "Invalid Input");
    //        return PartialView("_CardPaymentForm", cardPaymentVM);
    //    }

    //    if (!IsExpiryInFuture(cardPaymentVM.ExpiryDate))
    //    {
    //        ModelState.AddModelError("ExpiryDate", "Date must be in the future");
    //        return PartialView("_CardPaymentForm", cardPaymentVM);
    //    }

    //    // Create Payment and Models.Subscription

    //    try
    //    {
    //        var currentPeriodEnd = DateTime.UtcNow.AddDays(30);
    //        var payment = new Payment
    //        {
    //            PaymentProcessor = PaymentProcessor.Card,
    //            SubscriptionId = Guid.NewGuid().ToString(),
    //            PriceId = cardPaymentVM.Type,
    //            PaidUntilUtc = currentPeriodEnd,
    //            NextBillingUtc = currentPeriodEnd
    //        };

    //        var typeName = cardPaymentVM.Type.Replace(" FirstMonth", ""); // TODO: Handle this better
    //        var subscriptionType = await _context.SubscriptionTypes.FirstAsync(st => st.TypeName == typeName);
    //        var sub = new AFHP_NewsSite.Models.Subscription
    //        {
    //            User = user,
    //            SubscriptionType = subscriptionType,
    //            Price = subscriptionType.Price,
    //            Expires = payment.PaidUntilUtc.AddDays(GRACE_PERIOD), // Add Grace Period
    //            IsPaid = true,
    //            IsActive = true,
    //            Payment = payment
    //        };

    //        _context.Subscriptions.Add(sub);
    //        await _context.SaveChangesAsync();

    //        _logger.LogInformation("Saved new Subscription and Payment to database");

    //        //Added to to serve automatic claim assignment            
    //        var assignResult = await _subscriptionService.AssignClaimToUserWithSubscriptionAsync(user.Id, subscriptionType.TypeName);

    //        if (assignResult.IsSuccessful)
    //        {
    //            await _signInManager.RefreshSignInAsync(user);
    //            _logger.LogInformation($"Claim {subscriptionType.TypeName} assigned to {user.Email}");
    //        }
    //        else
    //        {
    //            _logger.LogWarning($"Claim assignment failed: {assignResult.StatusMessage}");
    //        }


    //        // Send confirmation email
    //        var success = await SendEmail(user);
    //        //In progress

    //        //// TODO: Check if sending email didn't succeed, display Retry button?

    //        cardPaymentVM.Redirect = "/Subscription/SubscriptionConfirmationEmail";
    //        ModelState.Remove(nameof(cardPaymentVM.Redirect)); // Important, or it will not get updated

    //        return PartialView("_CardPaymentForm", cardPaymentVM);

    //    }
    //    catch (Exception ex)
    //    {
    //        _logger.LogError("Unexpected error: {Message}", ex.Message);
    //        ModelState.AddModelError(string.Empty, $"Unexpected error: {ex.Message}");

    //        return PartialView("_CardPaymentForm", cardPaymentVM);
    //    }
    //}

    //NEW METHOD WITH CLAIM + ROLE ASSIGNMENT

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCardSubscription(CardPaymentVM cardPaymentVM)
    {
        if (User?.Identity?.IsAuthenticated != true)
        {
            ModelState.AddModelError(string.Empty, "You must be logged in to subscribe!");
            return PartialView("_CardPaymentForm", cardPaymentVM);
        }

        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            ModelState.AddModelError(string.Empty, "Could not find User");
            return PartialView("_CardPaymentForm", cardPaymentVM);
        }

        if (!await _subscriptionStatusService.CanSubscribe(user.Id))
        {
            ModelState.AddModelError(string.Empty, "Cannot subscribe, check if you already have a subscription");
            return PartialView("_CardPaymentForm", cardPaymentVM);
        }

        if (!ModelState.IsValid)
        {
            ModelState.AddModelError(string.Empty, "Invalid Input");
            return PartialView("_CardPaymentForm", cardPaymentVM);
        }

        if (!IsExpiryInFuture(cardPaymentVM.ExpiryDate))
        {
            ModelState.AddModelError("ExpiryDate", "Date must be in the future");
            return PartialView("_CardPaymentForm", cardPaymentVM);
        }

        try
        {
            var currentPeriodEnd = DateTime.UtcNow.AddDays(30);
            var payment = new Payment
            {
                PaymentProcessor = PaymentProcessor.Card,
                SubscriptionId = Guid.NewGuid().ToString(),
                PriceId = cardPaymentVM.Type,
                PaidUntilUtc = currentPeriodEnd,
                NextBillingUtc = currentPeriodEnd
            };

            var typeName = cardPaymentVM.Type; // .Replace(" FirstMonth", "");
            var subscriptionType = await _context.SubscriptionTypes.FirstAsync(st => st.TypeName == typeName);

            var sub = new AFHP_NewsSite.Models.Subscription
            {
                User = user,
                SubscriptionType = subscriptionType,
                Price = subscriptionType.Price,
                Expires = payment.PaidUntilUtc.AddDays(GRACE_PERIOD),
                IsPaid = true,
                IsActive = true,
                Payment = payment
            };

            _context.Subscriptions.Add(sub);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Saved new Subscription and Payment to database");

            // 🔑 New reusable method for claim + role assignment
            var assignResult = await AssignSubscriptionClaimAndReaderRoleAsync(user, subscriptionType.TypeName);

            if (assignResult.Succeeded)
            {
                await _signInManager.RefreshSignInAsync(user);
                _logger.LogInformation($"Subscription claim and Reader role assigned to {user.Email}");
            }
            else
            {
                _logger.LogWarning($"Claim/role assignment failed: {string.Join(", ", assignResult.Errors.Select(e => e.Description))}");
            }

            // Send confirmation email
            var success = await SendEmail(user);

            cardPaymentVM.Redirect = "/Subscription/SubscriptionConfirmationEmail";
            ModelState.Remove(nameof(cardPaymentVM.Redirect));

            return PartialView("_CardPaymentForm", cardPaymentVM);
        }
        catch (Exception ex)
        {
            _logger.LogError("Unexpected error: {Message}", ex.Message);
            ModelState.AddModelError(string.Empty, $"Unexpected error: {ex.Message}");
            return PartialView("_CardPaymentForm", cardPaymentVM);
        }
    }


    // 🆕 New private helper method
    private async Task<IdentityResult> AssignSubscriptionClaimAndReaderRoleAsync(ApplicationUser user, string subscriptionTypeName)
    {
        // Add subscription claim if not already present
        var claims = await _userManager.GetClaimsAsync(user);
        var hasSubscriptionClaim = claims.Any(c => c.Type == "Subscription");
        if (!hasSubscriptionClaim)
        {
            var claimResult = await _userManager.AddClaimAsync(user, new Claim("Subscription", subscriptionTypeName));
            if (!claimResult.Succeeded)
                return claimResult;
        }

        // Assign Reader role if not already assigned
        var isInRole = await _userManager.IsInRoleAsync(user, "Reader");
        if (!isInRole)
        {
            var roleResult = await _userManager.AddToRoleAsync(user, "Reader");
            if (!roleResult.Succeeded)
                return roleResult;
        }

        return IdentityResult.Success;
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateStripeSubscription([FromBody] PaymentInfo paymentInfo)
    {
        if (User?.Identity?.IsAuthenticated != true)
            return Json(new { success = false, message = "You must be logged in to subscribe!" });

        var userId = _userManager.GetUserId(User);
        if (userId == null)
            return Json(new { success = false, message = "Could not find User" });

        if (!await _subscriptionStatusService.CanSubscribe(userId))
            return Json(new { success = false, message = "Cannot subscribe, check if you already have a subscription" });

        // Also check privileged role?

        var user = await _context.Users
            .Include(u => u.Subscriptions)
            .ThenInclude(s => s.Payment)
            .FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null)
            return Json(new { success = false, message = "Could not find that user" });

        // TODO: If User is a first time subscriber: switch from "Basic" to "Basic FirstMonth" etc? Also see .Replace below
        //  Must manually use "webhooks" (Azure Function HTTP trigger) to switch back after a month to Basic? (Sprint 3))
        //    Or use daily cron function

        var paymentProcessor = PaymentProcessor.Stripe;
        StripeManager paymentManager = (StripeManager)_paymentProcessorHandler.GetPaymentManager(paymentProcessor);

        try
        {
            // TODO: Should sanitize the User input
            //   Or at least add string length to these in the form?
            var address = new AddressOptions
            {
                Line1 = paymentInfo.address.line1,
                City = paymentInfo.address.city,
                PostalCode = paymentInfo.address.postalCode,
                Country = paymentInfo.address.country
            };

            // Find the Users latest Stripe Customer Id
            string? stripeCustomerId = user.Subscriptions
                .Where(s => s.Payment.PaymentProcessor == PaymentProcessor.Stripe)
                .OrderByDescending(s => s.Created)
                .FirstOrDefault()
                ?.Payment.CustomerId;

            if (stripeCustomerId != null)
            {
                // Try to update existing Stripe Customer

                var updateOptions = new CustomerUpdateOptions
                {
                    InvoiceSettings = new CustomerInvoiceSettingsOptions
                    {
                        DefaultPaymentMethod = paymentInfo.paymentMethodId
                    },
                    Email = user.Email,
                    Name = $"{user.FirstName} {user.LastName}",
                    Address = address,
                };

                stripeCustomerId = await paymentManager.UpdateCustomer(stripeCustomerId, updateOptions);
            }

            // Either new customer or update failed
            if (stripeCustomerId == null)
            {
                // Create new Stripe Customer

                var customerOptions = new CustomerCreateOptions
                {
                    PaymentMethod = paymentInfo.paymentMethodId,
                    InvoiceSettings = new CustomerInvoiceSettingsOptions
                    {
                        DefaultPaymentMethod = paymentInfo.paymentMethodId
                    },
                    Email = user.Email,
                    Name = $"{user.FirstName} {user.LastName}",
                    Address = address
                };

                stripeCustomerId = await paymentManager.CreateCustomer(customerOptions);
            }

            var stripePriceId = paymentManager.GetPriceId(paymentInfo.plan);

            // Create Stripe Subscription

            var subscriptionOptions = new SubscriptionCreateOptions
            {
                Customer = stripeCustomerId,
                Items = new List<SubscriptionItemOptions> {
                    new SubscriptionItemOptions { Price = stripePriceId }
                },
                DefaultPaymentMethod = paymentInfo.paymentMethodId,
                Expand = new List<string> { "latest_invoice", "latest_invoice.payment_intent" }
            };

            var stripeSubscription = await paymentManager.CreateSubscription(subscriptionOptions);


            // NOTE: There is a chance that creating Stripe customer/subscription succeeds,
            // but storing it below in the database fails

            // Create Payment and Models.Subscription

            var currentPeriodEnd = stripeSubscription.Items.Data[0].CurrentPeriodEnd;
            var payment = new Payment
            {
                PaymentProcessor = paymentProcessor,
                CustomerId = stripeCustomerId,
                SubscriptionId = stripeSubscription.Id,
                PriceId = stripePriceId,
                PaidUntilUtc = currentPeriodEnd,
                NextBillingUtc = currentPeriodEnd // Stripe bill right after current period ends
            };

            var isPaid = stripeSubscription.LatestInvoice?.Status == "paid";

            //TODO: If isPaid is false here
            //   Schedule Azure Function to update flags later?
            //   Easier: Display a Refresh button to the user?
            // If isPaid = true: should set any previous subscription to IsActive = false

            var typeName = paymentInfo.plan; // .Replace(" FirstMonth", "");
            var subscriptionType = await _context.SubscriptionTypes.FirstAsync(st => st.TypeName == typeName);

            // TODO: If stripePrice != subscriptionType.Price we need to update Stripe with that price
            var stripePrice = stripeSubscription.Items.Data[0].Price.UnitAmountDecimal / 100 ?? 1;

            var sub = new AFHP_NewsSite.Models.Subscription
            {
                User = user,
                SubscriptionType = subscriptionType,
                Price = stripePrice,
                Expires = payment.PaidUntilUtc.AddDays(GRACE_PERIOD), // Add Grace Period
                IsPaid = isPaid,
                IsActive = isPaid,
                Payment = payment
            };

            _context.Subscriptions.Add(sub);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Saved new Subscription and Payment to database");

            // 🔑 New reusable method for claim + role assignment
            var assignResult = await AssignSubscriptionClaimAndReaderRoleAsync(user, subscriptionType.TypeName);

            if (assignResult.Succeeded)
            {
                await _signInManager.RefreshSignInAsync(user);
                _logger.LogInformation($"Subscription claim and Reader role assigned to {user.Email}");
            }
            else
            {
                _logger.LogWarning($"Claim/role assignment failed: {string.Join(", ", assignResult.Errors.Select(e => e.Description))}");
                // TODO: If we end up here the user will have a subscription and money will be charged but the user can't access content...
            }


            // OLD
            //var subscriptionType = await _context.SubscriptionTypes.FirstAsync(st => st.TypeName == typeName);//Added to to serve automatic claim assignment

            ////Added to to serve automatic claim assignment            
            //var assignResult = await _subscriptionService.AssignClaimToUserWithSubscriptionAsync(user.Id, subscriptionType.TypeName);

            //if (assignResult.IsSuccessful)
            //{
            //    await _signInManager.RefreshSignInAsync(user);
            //    _logger.LogInformation($"Claim {subscriptionType.TypeName} assigned to {user.Email}");
            //}
            //else
            //{
            //    _logger.LogWarning($"Claim assignment failed: {assignResult.StatusMessage}");
            //}


            // Send confirmation email
            var success = await SendEmail(user);
            // TODO: Check if sending email didn't succeed, display Retry button?

            var clientSecret = stripeSubscription.LatestInvoice?.ConfirmationSecret?.ClientSecret;
            return Json(new
            {
                success = true,
                clientSecret = clientSecret
            });
        }
        catch (StripeException ex)
        {
            // Should already have been logged in StripeManager
            var message = ex.StripeError?.Message ?? ex.Message;

            return Json(new
            {
                success = false,
                message = $"Stripe error: {message}"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError("Unexpected error: {Message}", ex.Message);

            return Json(new
            {
                success = false,
                message = $"Unexpected error: {ex.Message}"
            });
        }
    }

    static bool IsExpiryInFuture(string expiry)
    {
        if (!DateTime.TryParseExact(expiry, "MM/yy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime expDate))
            return false;

        expDate = new DateTime(expDate.Year, expDate.Month, DateTime.DaysInMonth(expDate.Year, expDate.Month)); // End of Month

        return expDate >= DateTime.Today;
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
