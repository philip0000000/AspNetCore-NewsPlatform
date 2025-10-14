using AFHP_NewsSite.Data;
using AFHP_NewsSite.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace AFHP_NewsSite.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ApplicationDbContext _context;
        public HomeController(ILogger<HomeController> logger, ApplicationDbContext context)
        {
            _logger = logger;
            _context = context;
        }

        public IActionResult Index()
        {
            return View();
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

        public IActionResult DisplayArticlesByCategory(string category)
        {
            if (string.IsNullOrWhiteSpace(category))
            {
                return RedirectToAction("Index");
            }

            var articles = _context.Articles
                .Include(a => a.Category)
                .Include(a => a.ArticleStatus) // Optional: if you want to show status info
                .Where(a => a.Category.Name == category)
                .OrderByDescending(a => a.PublishedTime)
                .ToList();

            ViewBag.Category = category;
            return View(articles);
        }

    }
}
