using AFHP_NewsSite.Models;
using AFHP_NewsSite.Services.SubscriptionActions;
using AFHP_NewsSite.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AFHP_NewsSite.Components
{
    public class UserMenuViewComponent : ViewComponent
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ISubscriptionStatusService _subscriptionStatusService;

        public UserMenuViewComponent(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ISubscriptionStatusService subscriptionStatusService)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _subscriptionStatusService = subscriptionStatusService;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var isAuthenticated = _signInManager.IsSignedIn(UserClaimsPrincipal);
            var user = isAuthenticated
                ? await _userManager.GetUserAsync(UserClaimsPrincipal) 
                : null;

            var userRoles = user != null
                ? await _userManager.GetRolesAsync(user)
                : new List<string>();

            var isAdmin = userRoles.Contains("Admin");
            var isEditor = userRoles.Contains("Editor");
            var isWriter = userRoles.Contains("Writer");
            var isPrivilegedUser = isAdmin || isEditor || isWriter;

            var hasSubscription = UserClaimsPrincipal.HasClaim(c => c.Type == "Subscription");
            var canSubscribe = user != null && await _subscriptionStatusService.CanSubscribeAsync(user.Id);

            //var showSubscribeButton = !isAuthenticated || (!isPrivilegedUser && canSubscribe);
            //var showDashboardButton = isPrivilegedUser;
            //var showMenuButton = isAuthenticated && !isPrivilegedUser && hasSubscription;

            var viewModel = new UserMenuVM
            {
                IsAuthenticated = isAuthenticated,
                IsAdmin = isAdmin,
                IsEditor = isEditor,
                IsWriter = isWriter,
                IsPrivilegedUser = isPrivilegedUser,
                HasSubscription = hasSubscription,
                CanSubscribe = canSubscribe
            };

            return View(viewModel);
        }
    }
}

// Old code from _MinimalLayout.cshtml

//@using AFHP_NewsSite.Services.SubscriptionActions
//@using Microsoft.AspNetCore.Identity
//@using AFHP_NewsSite.Models
//@inject UserManager<ApplicationUser> UserManager
//@inject SignInManager<ApplicationUser> SignInManager
//@inject ISubscriptionStatusService SubscriptionStatusService;

//var isAuthenticated = SignInManager.IsSignedIn(User);
//var user = isAuthenticated ? await UserManager.GetUserAsync(User) : null;
//var userRoles = user != null ? await UserManager.GetRolesAsync(user) : new List<string>();


//var isAdmin = userRoles.Contains("Admin");
//var isEditor = userRoles.Contains("Editor");
//var isWriter = userRoles.Contains("Writer");
//var isPrivilegedUser = isAdmin || isEditor || isWriter;

//var hasSubscription = User.HasClaim(c => c.Type == "Subscription");
////var showSubscribeButton = isAuthenticated && !isPrivilegedUser && !hasSubscription;
//var showDashboardButton = isPrivilegedUser;
//var showMenuButton = isAuthenticated && !isPrivilegedUser && hasSubscription;
//var canSubscribe = user != null && await SubscriptionStatusService.CanSubscribeAsync(user.Id);
////var userRoles = user != null && isAuthenticated ? UserManager.GetRolesAsync(user).Result : new List<string>(); 
//// UI logic
//var showSubscribeButton = !isAuthenticated || (!isPrivilegedUser && canSubscribe);
