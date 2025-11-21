using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AFHP_NewsSite.ViewModels.Roles;
using AFHP_NewsSite.Services.Claims_Roles;

namespace AFHP_NewsSite.Controllers
{
    [Authorize]
    public class RolesController : Controller
    {
        private readonly IRoleService _roleService;
        private readonly ILogger<RolesController> _logger;

        public RolesController(IRoleService roleService, ILogger<RolesController> logger)
        {
            _roleService = roleService;
            _logger = logger;
        }

        // GET: /Roles
        [HttpGet]
        public async Task<IActionResult> Index([FromQuery] RoleListFilterVM filter)
        {
            try
            {
                var result = await _roleService.GetRolesAsync(filter);
                ViewBag.Filter = filter;
                return View(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching roles in Index action.");
                return View("Error");
            }
        }

        // GET: /Roles/Create
        [HttpGet]
        public IActionResult Create()
        {
            return View(new RoleCreateVM());
        }

        // POST: /Roles/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(RoleCreateVM model)
        {
            if (!ModelState.IsValid) return View(model);

            try
            {
                var (result, id) = await _roleService.CreateAsync(model);
                if (result.Succeeded)
                {
                    TempData["Success"] = $"Role '{model.Name}' created successfully.";
                    return RedirectToAction(nameof(Index));
                }

                foreach (var e in result.Errors)
                    ModelState.AddModelError(string.Empty, e.Description);

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating role '{RoleName}'.", model?.Name);
                return View("Error");
            }
        }

        // GET: /Roles/Edit/{id}
        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            try
            {
                var vm = await _roleService.GetForEditAsync(id);
                if (vm == null) return NotFound();
                return View(vm);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching role for edit. RoleId: {RoleId}", id);
                return View("Error");
            }
        }

        // POST: /Roles/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(RoleEditVM model)
        {
            if (!ModelState.IsValid) return View(model);

            try
            {
                var result = await _roleService.UpdateAsync(model);
                if (result.Succeeded)
                {
                    TempData["Success"] = $"Role '{model.Name}' updated successfully.";
                    return RedirectToAction(nameof(Index));
                }

                foreach (var e in result.Errors)
                    ModelState.AddModelError(string.Empty, e.Description);

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating role '{RoleName}'.", model?.Name);
                return View("Error");
            }
        }

        // GET: /Roles/Details/{id}?page=1&pageSize=4
        [HttpGet]
        public async Task<IActionResult> Details(string id, int pageNumber = 1, int pageSize = 4)
        {
            try
            {
                var vm = await _roleService.GetDetailsAsync(id, pageNumber, pageSize);
                if (vm == null) return NotFound();
                return View(vm);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching role details. RoleId: {RoleId}", id);
                return View("Error");
            }
        }

        // POST: /Roles/SoftDelete/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SoftDelete(string id)
        {
            try
            {
                var result = await _roleService.SoftDeleteAsync(id);
                TempData[result.Succeeded ? "Success" : "Error"] =
                    result.Succeeded
                        ? "Role deactivated successfully."
                        : string.Join(" ", result.Errors.Select(e => e.Description));

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deactivating role. RoleId: {RoleId}", id);
                return View("Error");
            }
        }

        // POST: /Roles/Restore/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Restore(string id)
        {
            try
            {
                var result = await _roleService.RestoreAsync(id);
                TempData[result.Succeeded ? "Success" : "Error"] =
                    result.Succeeded
                        ? "Role restored successfully."
                        : string.Join(" ", result.Errors.Select(e => e.Description));

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error restoring role. RoleId: {RoleId}", id);
                return View("Error");
            }
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> ManageClaims(string roleId)
        {
            var roleClaimsEditViewModel = await _roleService.GetClaimsForEditAsync(roleId);
            if (roleClaimsEditViewModel == null)
            {
                TempData["Error"] = "The role was not found.";
                return RedirectToAction(nameof(Index));
            }
            return View(roleClaimsEditViewModel);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ManageClaims(RoleClaimsEditVM model)
        {
            if (!ModelState.IsValid)
                return View(model);

            try
            {
                var selected = model.Claims.Where(c => c.IsSelected).Select(c => c.ClaimId).ToList();
                var result = await _roleService.UpdateClaimsAsync(model.RoleId, selected);

                if (result.Succeeded)
                {
                    TempData["Success"] = "Role claims were updated successfully.";
                    return RedirectToAction(nameof(Details), new { id = model.RoleId });
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                var reload = await _roleService.GetClaimsForEditAsync(model.RoleId);
                return View(reload ?? model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error in Managing Role Claims. RoleName: {model.RoleName}");
                return View("Error");
            }
        }
    }
}

