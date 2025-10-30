using AFHP_NewsSite.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AFHP_NewsSite.ViewModels.Roles;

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
            try
            {
                return View(new RoleCreateVM());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error rendering Create Role form.");
                return View("Error");
            }
        }

        // POST: /Roles/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(RoleCreateVM model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return View(model);
                }

                var (result, id) = await _roleService.CreateAsync(model);
                if (result.Succeeded)
                {
                    TempData["Success"] = $"Role '{model.Name}' created successfully.";
                    return RedirectToAction(nameof(Index));
                }

                foreach (var e in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, e.Description);
                }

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
            try
            {
                if (!ModelState.IsValid)
                {
                    return View(model);
                }

                var result = await _roleService.UpdateAsync(model);
                if (result.Succeeded)
                {
                    TempData["Success"] = $"Role '{model.Name}' updated successfully.";
                    return RedirectToAction(nameof(Index));
                }

                foreach (var e in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, e.Description);
                }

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

        // POST: /Roles/Delete/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            try
            {
                var result = await _roleService.DeleteAsync(id);
                if (result.Succeeded)
                {
                    TempData["Success"] = "Role deleted.";
                }
                else
                {
                    TempData["Error"] = string.Join(" ", result.Errors.Select(e => e.Description));
                }

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting role. RoleId: {RoleId}", id);
                return View("Error");
            }
        }
    }
}
