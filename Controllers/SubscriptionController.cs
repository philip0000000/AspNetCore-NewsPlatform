using AFHP_NewsSite.Data;
using AFHP_NewsSite.Models;
using Azure.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public class SubscriptionController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IEmailSender _emailSender;
    private readonly ApplicationDbContext _context;
    private readonly ILogger<SubscriptionController> _logger;

    public SubscriptionController(UserManager<ApplicationUser> userManager, 
        IEmailSender emailSender, ApplicationDbContext context, ILogger<SubscriptionController> logger)
    {
        _userManager = userManager;
        _emailSender = emailSender;
        _context = context;
        _logger = logger;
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

    //public async Task<IActionResult> MySubscriptions()
    //{
    //    var user = await _userManager.GetUserAsync(User);
    //    var subscription = _context.Subscriptions
    //        .Include(s => s.SubscriptionType)
    //        .FirstOrDefault(s => s.UserId == user.Id);

    //    return View(subscription);
    //}





}
