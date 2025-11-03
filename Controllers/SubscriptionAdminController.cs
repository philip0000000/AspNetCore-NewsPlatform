using AFHP_NewsSite.Services;
using AFHP_NewsSite.ViewModels;
using AFHP_NewsSite.ViewModels.Subscription;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AFHP_NewsSite.Controllers
{
    [Authorize(Roles = "Admin")]
    public class SubscriptionAdminController : Controller
    {
        private readonly ISubscriptionService _subscriptionService;
        private readonly ILogger<SubscriptionAdminController> _logger;

        public SubscriptionAdminController(
            ISubscriptionService subscriptionService,
            ILogger<SubscriptionAdminController> logger)
        {
            _subscriptionService = subscriptionService;
            _logger = logger;
        }

        // GET: /SubscriptionAdmin
        public async Task<IActionResult> Index(SubscriptionListFilterVM filter)
        {
            var allPlans = await _subscriptionService.GetAllAsync();

            // Filtering
            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                allPlans = allPlans
                    .Where(p => p.TypeName.Contains(filter.Search, StringComparison.OrdinalIgnoreCase) ||
                                (p.Description?.Contains(filter.Search, StringComparison.OrdinalIgnoreCase) ?? false))
                    .ToList();
            }

            if (filter.IsActive.HasValue)
            {
                allPlans = allPlans
                    .Where(p => p.IsActive == filter.IsActive.Value)
                    .ToList();
            }

            // Pagination
            var totalCount = allPlans.Count;
            var pageSize = filter.PageSize > 0 ? filter.PageSize : 10;
            var pageNumber = filter.PageNumber > 0 ? filter.PageNumber : 1;

            var pagedItems = allPlans
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var result = new PagedResultVM<SubscriptionListItemVM>
            {
                Items = pagedItems,
                TotalCount = totalCount,
                PageNumber = pageNumber,
                PageSize = pageSize
            };

            ViewBag.Filter = filter;
            return View(result);
        }

        // GET: /SubscriptionAdmin/Create
        public IActionResult Create() => View();

        // POST: /SubscriptionAdmin/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(SubscriptionCreateVM model)
        {
            if (!ModelState.IsValid) return View(model);

            var success = await _subscriptionService.CreateAsync(model);
            TempData[success ? "Success" : "Error"] = success
                ? "Subscription plan created successfully."
                : "Failed to create subscription plan.";

            return RedirectToAction(nameof(Index));
        }

        // GET: /SubscriptionAdmin/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var plan = await _subscriptionService.GetByIdForEditAsync(id);
            if (plan == null) return NotFound();

            return View(plan);
        }

        // POST: /SubscriptionAdmin/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(SubscriptionEditVM model)
        {
            if (!ModelState.IsValid) return View(model);

            var success = await _subscriptionService.UpdateAsync(model);
            TempData[success ? "Success" : "Error"] = success
                ? "Subscription plan updated successfully."
                : "Failed to update subscription plan.";

            return RedirectToAction(nameof(Index));
        }

        // GET: /SubscriptionAdmin/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var plan = await _subscriptionService.GetDetailsAsync(id);
            if (plan == null) return NotFound();

            return View(plan);
        }

        // GET: /SubscriptionAdmin/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var plan = await _subscriptionService.GetDetailsAsync(id);
            if (plan == null) return NotFound();

            return View(plan);
        }

        //// POST: /SubscriptionAdmin/Delete/5
        //[HttpPost, ActionName("Delete")]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> DeleteConfirmed(int id)
        //{
        //    try
        //    {
        //        var success = await _subscriptionService.DeleteAsync(id);
        //        TempData[success ? "Success" : "Error"] = success
        //            ? "Subscription plan deleted successfully."
        //            : "Failed to delete subscription plan.";
        //    }
        //    catch (Exception ex)
        //    {
        //        _logger.LogError(ex, "Error deleting subscription plan. PlanId: {PlanId}", id);
        //        TempData["Error"] = "Something went wrong while deleting the plan.";
        //    }

        //    return RedirectToAction(nameof(Index));
        //}
    }
}
