using AFHP_NewsSite.Services.Claims_Roles;
using AFHP_NewsSite.ViewModels;
using AFHP_NewsSite.ViewModels.Claims;
using ASPNETCoreIdentityDemo.ViewModels.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AFHP_NewsSite.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ClaimsController : Controller
    {
        private readonly IClaimsService _claimsService;
        private readonly ILogger<ClaimsController> _logger;

        public ClaimsController(IClaimsService claimsService, ILogger<ClaimsController> logger)
        {
            _claimsService = claimsService;
            _logger = logger;
        }

        // GET: /Claims
        public async Task<IActionResult> Index(string? search, string? category, int pageNumber = 1, int pageSize = 5)
        {
            try
            {
                var result = await _claimsService.GetPagedClaimsAsync(search, category, pageNumber, pageSize);
                ViewBag.Search = search;
                ViewBag.Category = category;
                return View(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading claims list");
                TempData["Error"] = "Something went wrong while fetching claims.";
                return View(new PagedResultVM<ClaimListItemVM>());
            }
        }

        // GET: /Claims/Create
        public IActionResult Create() => View(new ClaimEditVM { IsActive = true });

        // POST: /Claims/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ClaimEditVM model)
        {
            if (!ModelState.IsValid) return View(model);

            try
            {
                var result = await _claimsService.CreateClaimAsync(model);
                if (result.Success)
                {
                    TempData["Success"] = result.Message;
                    return RedirectToAction(nameof(Index));
                }

                ModelState.AddModelError(string.Empty, result.Message);
                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while creating claim");
                TempData["Error"] = "An unexpected error occurred.";
                return View(model);
            }
        }

        // GET: /Claims/Edit/{id}
        public async Task<IActionResult> Edit(Guid id)
        {
            try
            {
                var claim = await _claimsService.GetClaimByIdAsync(id);
                if (claim == null)
                {
                    TempData["Error"] = "Claim not found.";
                    return RedirectToAction(nameof(Index));
                }
                return View(claim);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading claim for edit");
                TempData["Error"] = "An error occurred while loading the claim.";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: /Claims/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ClaimEditVM model)
        {
            if (!ModelState.IsValid) return View(model);

            try
            {
                var result = await _claimsService.UpdateClaimAsync(model);
                if (result.Success)
                {
                    TempData["Success"] = result.Message;
                    return RedirectToAction(nameof(Index));
                }

                ModelState.AddModelError(string.Empty, result.Message);
                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while updating claim");
                TempData["Error"] = "An unexpected error occurred.";
                return View(model);
            }
        }

        // GET: /Claims/Delete/{id} (soft delete confirmation)
        public async Task<IActionResult> Delete(Guid id)
        {
            try
            {
                var claim = await _claimsService.GetClaimByIdAsync(id);
                if (claim == null)
                {
                    TempData["Error"] = "Claim not found.";
                    return RedirectToAction(nameof(Index));
                }
                return View(claim);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading claim for deletion");
                TempData["Error"] = "Something went wrong while preparing deletion.";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: /Claims/Delete/{id} (soft delete)
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SoftDeleteConfirmed(Guid id)
        {
            try
            {
                var success = await _claimsService.SoftDeleteClaimAsync(id);
                TempData[success ? "Success" : "Error"] = success
                    ? "Claim deactivated successfully."
                    : "Failed to deactivate claim.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deactivating claim");
                TempData["Error"] = "Something went wrong while deactivating claim.";
            }
            return RedirectToAction(nameof(Index));
        }

        // GET: /Claims/Details/{id}
        [HttpGet]
        public async Task<IActionResult> Details(Guid id)
        {
            try
            {
                var claim = await _claimsService.GetClaimDetailsAsync(id);
                if (claim == null)
                {
                    TempData["Error"] = "Claim not found.";
                    return RedirectToAction(nameof(Index));
                }

                return View(claim);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading claim details. ClaimId: {ClaimId}", id);
                TempData["Error"] = "Something went wrong while loading claim details.";
                return RedirectToAction(nameof(Index));
            }
        }


    }
}

