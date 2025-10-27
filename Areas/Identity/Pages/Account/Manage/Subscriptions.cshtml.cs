using AFHP_NewsSite.Data;
using AFHP_NewsSite.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace AFHP_NewsSite.Areas.Identity.Pages.Account.Manage
{
    public class SubscriptionModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public SubscriptionModel(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [TempData]
        public string StatusMessage { get; set; } = string.Empty;

        public List<Subscription> Subscriptions { get; set; } = new List<Subscription>();

        public async Task<IActionResult> OnGetAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return NotFound($"Unable to load user with ID '{_userManager.GetUserId(User)}'");

            Subscriptions = await GetUserSubscriptions(user.Id);

            return Page();
        }

        private async Task<List<Subscription>> GetUserSubscriptions(string id)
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
