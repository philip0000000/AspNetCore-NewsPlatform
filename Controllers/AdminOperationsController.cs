using AFHP_NewsSite.Models.DTOs;
using AFHP_NewsSite.Services.Interfaces;
using AFHP_NewsSite.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AFHP_NewsSite.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminOperationsController : Controller
    {
        private readonly IAdminOperationsService _adminService;

        public AdminOperationsController(IAdminOperationsService adminService)
        {
            _adminService = adminService;
        }

        public IActionResult Index()
        {
            return View();
        }

        public async Task<IActionResult> Users()
        {
            var users = await _adminService.GetAllUsersAsync();
            return View(users);
        }

        [HttpGet]
        public async Task<IActionResult> EditUserRole(string userId)
        {
            var user = await _adminService.GetUserByIdAsync(userId);
            if (user == null) return NotFound();

            var currentRole = user.Roles.FirstOrDefault() ?? "None";
            var allRoles = new List<string> { "Reader", "Writer", "Editor", "Admin" };

            var vm = new EditUserRoleVM
            {
                UserId = user.Id,
                Email = user.Email,
                FullName = user.FullName,
                CurrentRole = currentRole,
                NewRole = currentRole,
                AvailableRoles = allRoles
            };

            return View(vm);
        }


        [HttpPost]
        public async Task<IActionResult> EditUserRole(string userId, string newRole)
        {
            var success = await _adminService.UpdateUserRoleAsync(userId, newRole);
            TempData[success ? "Success" : "Error"] = success
                ? "User role updated successfully."
                : "Failed to update user role.";

            return RedirectToAction("Users");
        }

        [HttpPost]
        public async Task<IActionResult> ToggleUserStatus(string userId)
        {
            try
            {
                var success = await _adminService.ToggleUserStatusAsync(userId);
                TempData[success ? "Success" : "Error"] = success
                    ? "User status updated."
                    : "Failed to update user status.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Exception occurred: {ex.Message}";
            }

            return RedirectToAction("Users");
        }




        [HttpPost]
        public async Task<IActionResult> DeleteUser(string userId)
        {
            var success = await _adminService.DeleteUserAsync(userId);
            TempData[success ? "Success" : "Error"] = success
                ? "User deleted successfully."
                : "Failed to delete user.";

            return RedirectToAction("Users");
        }

        [HttpGet]
        public IActionResult AddEmployee()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> AddEmployee(string email, string password, string role, string firstName, string lastName)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(role))
            {
                TempData["Error"] = "Missing required fields.";
                return View();
            }

            var success = await _adminService.CreateEmployeeAsync(email, password, role, firstName, lastName);
            TempData[success ? "Success" : "Error"] = success
                ? "Employee created successfully."
                : "Failed to create employee.";

            return RedirectToAction("Users");
        }

        public async Task<IActionResult> SubscriptionStats()
        {
            var stats = await _adminService.GetSubscriptionStatsAsync();
            return View(stats);
        }

        public async Task<IActionResult> Articles(bool includeArchived = false)
        {
            var articles = await _adminService.GetAllArticlesAsync(includeArchived);
            return View(articles);
        }

        //public async Task<IActionResult> SiteAnalytics()
        //{
        //    var analytics = await _adminService.GetSiteAnalyticsAsync();
        //    return View(analytics);
        //}

        [HttpPost]
        public async Task<IActionResult> TriggerNewsletter()
        {
            await _adminService.TriggerNewsletterAsync();
            TempData["Success"] = "Newsletter function triggered.";
            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> TriggerArchive()
        {
            await _adminService.TriggerArchiveAsync();
            TempData["Success"] = "Archive function triggered.";
            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> TriggerResize()
        {
            await _adminService.TriggerImageResizeAsync();
            TempData["Success"] = "Image resize function triggered.";
            return RedirectToAction("Index");
        }
    }
}
