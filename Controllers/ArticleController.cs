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

        // List of all articles
        public async Task<IActionResult> Index()
        {
            var articles = await _articleService.GetAllArticlesAsync();
            return View(articles);
        }

        // Display articles filtered by category

        [HttpGet("in/{category}")] //Adding route attribute for SEO-friendly URLs
        public async Task<IActionResult> DisplayArticlesByCategory(string category)
        {
            var articles = await _articleService.GetArticlesByCategoryAsync(category);
            ViewBag.Category = category;
            return View(articles);
        }

        // Show full or preview article based on subscription
        
        [HttpGet("article/{slug}/{id:int}")] // Added SEO-friendly URL
        public async Task<IActionResult> ArticleDetails(string slug, int id)
        {
            if (string.IsNullOrWhiteSpace(slug) || id <= 0)
                return BadRequest("Missing or invalid article slug or ID.");

            var article = await _articleService.GetAndTrackArticleBySlugAndIdAsync(slug, id);
            if (article == null)
                return NotFound();

            if (!User.Identity.IsAuthenticated)
                return View("PreviewArticle", article);

            bool hasSubscription = User.HasClaim("Subscription", "Active");
            bool hasPrivilegedRole = User.IsInRole("Admin") || User.IsInRole("Editor") || User.IsInRole("Writer");

            if (hasSubscription || hasPrivilegedRole)
                return View("FullArticle", article);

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