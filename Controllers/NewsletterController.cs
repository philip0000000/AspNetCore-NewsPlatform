
using AFHP_NewsSite.Enums;
using AFHP_NewsSite.Models;
using AFHP_NewsSite.Services;
using AFHP_NewsSite.Services.Claims_Roles;
using AFHP_NewsSite.Services.Newsletter;
using AFHP_NewsSite.ViewModels;
using AFHP_NewsSite.ViewModels.Employee;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AFHP_NewsSite.Controllers
{
    public class NewsletterController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly INewsletterService _newsletterService;
        private readonly IUserService _userService;
        private readonly IAnalyticsService _analyticsService;
        private readonly INewsletterTemplateService _templateService;

        public NewsletterController(
            UserManager<ApplicationUser> userManager,
            INewsletterService newsletterService,
            IUserService userService,
            IAnalyticsService analyticsService,
            INewsletterTemplateService templateService)
        {
            _userManager = userManager;
            _newsletterService = newsletterService;
            _userService = userService;
            _analyticsService = analyticsService;
            _templateService = templateService;
        }

        // GET: /Newsletter/Manage
        public async Task<IActionResult> Manage()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user?.Id == null)
                return RedirectToAction("Index", "Home");

            var userDetails = await _userService.GetUserDetailsAsync(user.Id);
            if (userDetails == null)
                return RedirectToAction("Index", "Home");

            var isSubscribed = await _newsletterService.IsSubscribedAsync(user.Id);

            NewsletterSubscriptionEntity? subscription = null;
            if (isSubscribed)
            {
                try
                {
                    var response = await _newsletterService.GetSubscribersAsync();
                    subscription = response.FirstOrDefault(s => s.RowKey == user.Id);
                }
                catch
                {
                    subscription = null;
                }
            }

            return View(new NewsletterViewModel
            {
                IsSubscribed = isSubscribed,
                UserDetails = userDetails,
                Tier = subscription?.Tier ?? SubscriptionTier.Basic,
                Category = subscription?.Category ?? NewsletterCategory.Local
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Manage(NewsletterViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user?.Id == null)
                return RedirectToAction("Index", "Home");

            if (!ModelState.IsValid)
                return View(model);

            // ✅ Force Basic tier for all non-admin users
            if (User?.HasClaim("Subscription", "Basic") ?? false)
            {
                model.Tier = SubscriptionTier.Basic;
            }

            await _newsletterService.UpdateSubscriptionAsync(user.Id, model.Tier, model.Category);

            TempData["Message"] = "✅ Your personalization has been updated.";
            return RedirectToAction("Manage");
        }



        // POST: /Newsletter/ToggleNewsletter
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleNewsletter(
            bool subscribe,
            SubscriptionTier tier = SubscriptionTier.Basic,
            NewsletterCategory category = NewsletterCategory.Local)
        {
            var user = await _userManager.GetUserAsync(User);
            if (string.IsNullOrWhiteSpace(user?.Email))
                return RedirectToAction("Index", "Home");

            var userDetails = await _userService.GetUserDetailsAsync(user.Id);
            if (userDetails == null || !userDetails.HasActiveSubscription)
                return RedirectToAction("Index", "Subscription");

            if (subscribe)
            {
                var entity = new NewsletterSubscriptionEntity
                {
                    RowKey = user.Id,
                    Email = user.Email,
                    Tier = tier,
                    Category = category,
                    IsSubscribed = true,
                    SubscribedOn = DateTime.UtcNow
                };

                await _newsletterService.SubscribeAsync(user.Id, user.Email, tier, category);
                await _newsletterService.SendConfirmationEmailAsync(user.Email, true, tier);

                return View("NewsletterSubscribed");
            }

            await _newsletterService.UnsubscribeAsync(user.Id);
            await _newsletterService.SendConfirmationEmailAsync(user.Email, false);

            return View("NewsletterUnsubscribed");
        }

        // POST: /Newsletter/SendWeeklyNewsletter
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendWeeklyNewsletter()
        {
            await _newsletterService.SendWeeklyNewsletterAsync(async sub =>
            {
                var userDetails = await _userService.GetUserDetailsAsync(sub.RowKey);
                var mostViewed = await _analyticsService.GetMostViewedArticlesAsync();
                var mostLiked = await _analyticsService.GetMostLikedArticlesAsync();

                // ✅ Now returns NewsletterDigestResult
                var digest = _templateService.BuildWeeklyDigest(sub, userDetails, mostViewed, mostLiked);
                return digest.HtmlContent;
            });

            return Ok("Weekly newsletter sent with analytics content.");
        }

        // GET: /Newsletter/PreviewNewsletter
        [HttpGet]
        public IActionResult PreviewNewsletter()
        {
            return View(new NewsletterPreviewVM
            {
                Tier = SubscriptionTier.Basic,
                Category = NewsletterCategory.Local
            });
        }

        // POST: /Newsletter/PreviewNewsletter
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PreviewNewsletter(NewsletterPreviewVM model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var sub = new NewsletterSubscriptionEntity
            {
                Tier = model.Tier,
                Category = model.Category,
                IsSubscribed = true
            };

            var userDetails = new UserDetailsVM
            {
                FirstName = model.FirstName,
                UserName = string.IsNullOrWhiteSpace(model.UserName) ? "Subscriber" : model.UserName
            };

            model.MostViewedArticles = await _analyticsService.GetMostViewedArticlesAsync();
            model.MostLikedArticles = await _analyticsService.GetMostLikedArticlesAsync();

            // ✅ Use NewsletterDigestResult
            var digest = _templateService.BuildWeeklyDigest(
                sub,
                userDetails,
                model.MostViewedArticles,
                model.MostLikedArticles
            );

            model.HtmlContent = digest.HtmlContent;

            return View(model);
        }
    }
}

