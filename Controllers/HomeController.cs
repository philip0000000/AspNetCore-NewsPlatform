using AFHP_NewsSite.Data;
using AFHP_NewsSite.Models;
using AFHP_NewsSite.Services.Claims_Roles;
using AFHP_NewsSite.Services.Newsletter;
using AFHP_NewsSite.ViewModels;
using AFHP_NewsSite.ViewModels.Employee;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace AFHP_NewsSite.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly INewsletterService _newsletterService;
        private readonly IUserService _userService;

        public HomeController(ILogger<HomeController> logger,
            UserManager<ApplicationUser> userManager,
            INewsletterService newsletterService,
            IUserService userService)
        {
            _logger = logger;  
            _userManager = userManager;
            _newsletterService = newsletterService;
            _userService = userService;


        }

       
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);

            var userDetails = user != null
                ? await _userService.GetUserDetailsAsync(user.Id)
                : new UserDetailsVM();

            var isSubscribed = user != null
                && await _newsletterService.IsSubscribedAsync(user.Id);

            var model = new NewsletterViewModel
            {
                IsSubscribed = isSubscribed,
                UserDetails = userDetails
            };

            return View(model);
        }


        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        public IActionResult About()
        {
            return View();
        }

        public IActionResult Contact()
        {
            return View();
        }
       
    }
}
