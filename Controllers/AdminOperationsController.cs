using AFHP_NewsSite.Models;
using AFHP_NewsSite.Services;
using AFHP_NewsSite.Services.Claims_Roles;
using AFHP_NewsSite.Services.Interfaces;
using AFHP_NewsSite.ViewModels;
using AFHP_NewsSite.ViewModels.Employee;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AFHP_NewsSite.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminOperationsController : Controller
    {
        private readonly IAdminOperationsService _adminService;
        private readonly RoleManager<ApplicationRole> _roleManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IRoleService _roleService;

        public AdminOperationsController(
            IAdminOperationsService adminService,
            RoleManager<ApplicationRole> roleManager,
            UserManager<ApplicationUser> userManager,
            IRoleService roleService)
        {
            _adminService = adminService;
            _roleManager = roleManager;
            _userManager = userManager;
            _roleService = roleService;
        }

        //TO DO:Add cancel subscription management

        [HttpGet]
        public IActionResult Index()
        {
            
            return View();
        }

      
        [HttpGet]
        public async Task<IActionResult> Users(string? search, string? role, bool? isActive, int pageNumber = 1, int pageSize = 10)
        {
            var users = await _adminService.GetFilteredUsersAsync(search, role, isActive, pageNumber, pageSize);

            ViewBag.Filter = new UserListFilterVM
            {
                Search = search,
                Role = role,
                IsActive = isActive,
                PageSize = pageSize
            };

            var allRoles = await _roleService.GetAllRolesAsync();
            ViewBag.RolesList = allRoles
                .Select(r => new SelectListItem(r, r, role == r)).ToList();

            return View(users);
        }

        [HttpGet]
        public async Task<IActionResult> GetAllArticles(bool includeArchived = false)
        {
            var articles = await _adminService.GetAllArticlesAsync(includeArchived);
            return View("Index", "Article");
        }

        // Future analytics endpoint
        // [HttpGet]
        // public async Task<IActionResult> SiteAnalytics()
        // {
        //     var analytics = await _adminService.GetSiteAnalyticsAsync();
        //     return View(analytics);
        // }

        [HttpGet]
        public async Task<IActionResult> SubscriptionStats()
        {
            var viewModel = await _adminService.GetSubsByTypeStatsAsync();

            return View(viewModel);
        }

        [HttpGet]
        public async Task<IActionResult> RevenueByPlanStats()
        {
            var viewModel = await _adminService.GetSubsRevenueByTypeStatsAsync();

            return Json(new
            {
                labels = viewModel.Labels,
                data = viewModel.Data,
            });
        }

        [HttpPost]
        public async Task<IActionResult> SubsByMonthStats([FromBody] StatsDTO input)
        {
            var viewModel = await _adminService.GetSubsByMonthStatsAsync(input.year ?? 2025);

            return Json(new
            {
                labels = viewModel.Labels,
                data = viewModel.Data,
            });
        }

        [HttpGet]
        public async Task<IActionResult> Subscriptions(string? search, string? role, bool? isActive, int pageNumber = 1, int pageSize = 10)
        {
            var users = await _adminService.GetFilteredUsersWithSubscriptionsAsync(search, isActive, pageNumber, pageSize);

            ViewBag.Filter = new UserSubscriptionsFilterVM
            {
                Search = search,
                IsActive = isActive,
                PageNumber = pageNumber,
                PageSize = pageSize
            };

            return View(users);
        }
    }

    public record StatsDTO
    {
        public int? year { get; set; }
    }
}

