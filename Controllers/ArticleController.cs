//using AFHP_NewsSite.Data;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.EntityFrameworkCore;

//namespace AFHP_NewsSite.Controllers
//{
//    public class ArticleController : Controller
//    {
//        private readonly ApplicationDbContext _context;

//        public ArticleController(ApplicationDbContext context)
//        {
//            _context = context;
//        }
//        public IActionResult Index()
//        {
//            return View();
//        }

//        public IActionResult DisplayArticlesByCategory(string category)
//        {
//            if (string.IsNullOrWhiteSpace(category))
//            {
//                return RedirectToAction("Index");
//            }

//            var articles = _context.Articles
//                .Include(a => a.Category)
//                .Where(a => a.Category.Name == category)
//                .ToList();

//            ViewBag.Category = category;
//            return View(articles);
//        }

//        public IActionResult ArticleDetails(int id)
//        {
//            var article = _context.Articles
//                .Include(a => a.Category)
//                .FirstOrDefault(a => a.Id == id);

//            if (article == null)
//                return NotFound();
//            article.Views++;
//            _context.SaveChanges();

//            return View(article);
//        }


//    }
//}

using AFHP_NewsSite.Models;
using AFHP_NewsSite.Services;
using Microsoft.AspNetCore.Mvc;

namespace AFHP_NewsSite.Controllers
{
    public class ArticleController : Controller
    {
        private readonly IArticleService _articleService;

        public ArticleController(IArticleService articleService)
        {
            _articleService = articleService;
        }

        // Home or landing view
        public async Task<IActionResult> Index()
        {
            var articles = await _articleService.GetAllArticlesAsync();
            return View(articles);
        }

        // Display articles filtered by category
        public async Task<IActionResult> DisplayArticlesByCategory(string category)
        {
            var articles = await _articleService.GetArticlesByCategoryAsync(category);
            ViewBag.Category = category;
            return View(articles);
        }

        // Show full or preview article based on subscription
        public async Task<IActionResult> ArticleDetails(int id)
        {
            var article = await _articleService.GetAndTrackArticleAsync(id);
            if (article == null)
                return NotFound();

            if (!User.Identity.IsAuthenticated)
            {
                return View("PreviewArticle", article);
            }

            if (User.HasClaim("Subscription", "Active") ||
                User.IsInRole("Admin") || User.IsInRole("Editor") || User.IsInRole("Writer"))
            {
                return View("FullArticle", article);
            }

            return View("PreviewArticle", article);
        }

        // CREATE: Show form
        public IActionResult Create()
        {
            return View();
        }

        // CREATE: Handle form submission
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Article article)
        {
            if (ModelState.IsValid)
            {
                await _articleService.CreateArticleAsync(article);
                return RedirectToAction(nameof(Index));
            }
            return View(article);
        }

        // EDIT: Show form
        public async Task<IActionResult> Edit(int id)
        {
            var article = await _articleService.GetArticleByIdAsync(id);
            if (article == null)
                return NotFound();

            return View(article);
        }

        // EDIT: Handle form submission
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Article article)
        {
            if (ModelState.IsValid)
            {
                await _articleService.UpdateArticleAsync(article);
                return RedirectToAction(nameof(Index));
            }
            return View(article);
        }

        // DELETE: Confirm page
        public async Task<IActionResult> Delete(int id)
        {
            var article = await _articleService.GetArticleByIdAsync(id);
            if (article == null)
                return NotFound();

            return View(article);
        }

        // DELETE: Handle confirmation
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await _articleService.DeleteArticleAsync(id);
            return RedirectToAction(nameof(Index));
        }
    }
}