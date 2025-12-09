using AFHP_NewsSite.Models;
using AFHP_NewsSite.Models.DTOs;
using AFHP_NewsSite.Services.Claims_Roles;
using AFHP_NewsSite.Services.Interfaces;
using AFHP_NewsSite.ViewModels;
using AFHP_NewsSite.ViewModels.Employee;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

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
        public async Task<IActionResult> Users(
            string? search, string? role, bool? isActive,
            int sortColumn = 0, bool sortOrder = false, // Default Email column, Ascending
            int pageNumber = 1, int pageSize = 10)
        {
            var users = await _adminService.GetFilteredUsersAsync(
                search, role, isActive,
                sortColumn, sortOrder, SortUsersColumnFunc,
                pageNumber, pageSize);

            ViewBag.SortedColumn = sortColumn;
            ViewBag.SortOrder = new bool[3] { true, true, true };
            if (sortColumn >= 0 && sortColumn < 3)
                ViewBag.SortOrder[sortColumn] = !sortOrder;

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

        // Delegate
        private IQueryable<ApplicationUser> SortUsersColumnFunc(IQueryable<ApplicationUser> users, int column, bool order)
        {
            if (column < 0 || column > 2)
                return users;

            var columnName = new[] {
                "Email", "Full Name", "RegistrationDate"
            }[column];

            users = column switch
            {
                1 => order ?
                  users.OrderByDescending(u => u.FirstName).ThenByDescending(u => u.LastName) :
                  users.OrderBy(u => u.FirstName).ThenBy(u => u.LastName),

                0 or 2 => order ?
                  users.OrderByDescending(u => EF.Property<object>(u, columnName)) :
                  users.OrderBy(u => EF.Property<object>(u, columnName))
            };

            return users;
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
            var viewModel = await _adminService.GetSubsByMonthStatsAsync(input.year ?? DateTime.UtcNow.Year);

            return Json(new
            {
                labels = viewModel.Labels,
                data = viewModel.Data,
            });
        }

        [HttpGet]
        public async Task<IActionResult> Subscriptions(
            string? search, string? type, bool? isActive,
            int sortColumn = 0, bool sortOrder = false, // Default Email column, Ascending
            int pageNumber = 1, int pageSize = 10)
        {
            var users = await _adminService.GetFilteredUsersWithSubscriptionsAsync(
                search, type, isActive,
                sortColumn, sortOrder, SortSubscriptionsColumnFunc,
                pageNumber, pageSize);

            ViewBag.SortedColumn = sortColumn;
            ViewBag.SortOrder = new bool[10] { true, true, true, true, true, true, true, true, true, true };
            if (sortColumn >= 0 && sortColumn < 10)
                ViewBag.SortOrder[sortColumn] = !sortOrder;

            ViewBag.Filter = new UserSubscriptionsFilterVM
            {
                Search = search,
                Type = type,
                IsActive = isActive,
                PageNumber = pageNumber,
                PageSize = pageSize
            };

            var allTypes = await _adminService.GetSubscriptionTypesAsync();
            ViewBag.TypesList = allTypes
                .Select(t => new SelectListItem(t.TypeName, t.TypeName, type == t.TypeName)).ToList();

            return View(users);
        }

        // Delegate
        private IQueryable<UserSubscriptionsDto> SortSubscriptionsColumnFunc(IQueryable<UserSubscriptionsDto> usersDTO, int column, bool order)
        {
            if (column < 0 || column > 9)
                return usersDTO;

            var columnName = new[] {
                "Email", "Full Name", "Created", "Type", "Price", "PaymentProcessor", "IsPaid", "NextBillingUtc", "Expires", "IsActive"
            }[column];

            usersDTO = column switch
            {
                0 => order ?
                  usersDTO.OrderByDescending(dto => dto.User.Email) :
                  usersDTO.OrderBy(dto => dto.User.Email),

                1 => order ?
                  usersDTO.OrderByDescending(dto => dto.User.FirstName).ThenByDescending(dto => dto.User.LastName) :
                  usersDTO.OrderBy(dto => dto.User.FirstName).ThenBy(dto => dto.User.LastName),

                3 => order ?
                  usersDTO.OrderByDescending(dto => dto.LatestSub.SubscriptionType.TypeName) :
                  usersDTO.OrderBy(dto => dto.LatestSub.SubscriptionType.TypeName),

                5 or 7 => order ?
                  usersDTO.OrderBy(dto => EF.Property<object>(dto.LatestSub.Payment, columnName)) :
                  usersDTO.OrderByDescending(dto => EF.Property<object>(dto.LatestSub.Payment, columnName)),

                2 or 4 or 8 => order ?
                  usersDTO.OrderByDescending(dto => EF.Property<object>(dto.LatestSub, columnName)) :
                  usersDTO.OrderBy(dto => EF.Property<object>(dto.LatestSub, columnName)),

                6 or 9 => order ?
                  usersDTO.OrderBy(dto => (bool) EF.Property<object>(dto.LatestSub, columnName) ? "Yes" : "No") :
                  usersDTO.OrderByDescending(dto => (bool) EF.Property<object>(dto.LatestSub, columnName) ? "Yes" : "No"),
            };

            return usersDTO;
        }
    }
}

