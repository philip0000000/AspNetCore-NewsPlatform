using AFHP_NewsSite.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AFHP_NewsSite.Controllers
{
    public class ArticleController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ArticleController(ApplicationDbContext context)
        {
            _context = context;
        }
        public IActionResult Index()
        {
            return View();
        }

        public IActionResult DisplayArticlesByCategory(string category)
        {
            if (string.IsNullOrWhiteSpace(category))
            {
                return RedirectToAction("Index");
            }

            var articles = _context.Articles
                .Include(a => a.Category)
                .Where(a => a.Category.Name == category)
                .ToList();

            ViewBag.Category = category;
            return View(articles);
        }

        public IActionResult ArticleDetails(int id)
        {
            var article = _context.Articles
                .Include(a => a.Category)
                .FirstOrDefault(a => a.Id == id);

            if (article == null)
                return NotFound();
            article.Views++;
            _context.SaveChanges();

            return View(article);
        }


    }
}
