using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using AFHP_NewsSite.Models;

public class SubscribtionController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;

    public SubscribtionController(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public IActionResult Index()
    {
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
        var hasSubscription = user?.HasSubscribtion ?? false; //HasSubscribtions == IsActive

        if (roles.Contains("Admin") || roles.Contains("Editor") || roles.Contains("Writer") || hasSubscription)
            return defaultView;

        return loggedInView;
    }
}