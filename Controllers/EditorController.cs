using AFHP_NewsSite.Models;
using AFHP_NewsSite.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AFHP_NewsSite.Controllers
{
    [Authorize(Roles = $"{Roles.Editor},{Roles.Admin}")]
    public class EditorController : Controller
    {
        private IArticleService _articleService;
        public EditorController(IArticleService articleService)
        {
            _articleService = articleService;
        }
        public async Task<IActionResult> Index()
        {
            var articles = await _articleService.GetAllArticlesAsync();
            return View(articles);
        }

        public async Task<IActionResult> ApproveArticle(int id)
        {
            await _articleService.ApproveArticleAsync(id);
            TempData["SuccessMessage"] = "Article approved successfully.";
            return RedirectToAction("Index"); //test ArticlesForReview
        }

        [HttpGet]
        public async Task<IActionResult> RejectArticle(int id)
        {
            var article = await _articleService.GetArticleByIdAsync(id);
            if (article == null)
            {
                return NotFound();
            }
            return View(article);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectArticle(int id, string note)
        {
            if (string.IsNullOrWhiteSpace(note))
            {
                ModelState.AddModelError("note", "A rejection note is required.");
                var article = await _articleService.GetArticleByIdAsync(id);
                return View(article);
            }

            await _articleService.RejectArticleAsync(id, note);
            TempData["SuccessMessage"] = "Article rejected successfully.";
            return RedirectToAction("Index");
        }

        [HttpGet]
        public async Task<IActionResult> ReviewArticle(int id)
        {
            var article = await _articleService.GetArticleByIdAsync(id);
            if (article == null)
            {
                return NotFound();
            }
            return View(article);
        }

        [HttpPost]
        public async Task<IActionResult> ReviewArticle(int id, string note)
        {
            await _articleService.AddFeedbackAsync(id, note);
            TempData["SuccessMessage"] = "Feedback added successfully.";
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> PublishArticle(int id)
        {
            await _articleService.PublishArticleAsync(id);
            TempData["SuccessMessage"] = "Article published successfully.";
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> ToggleEditorsChoice(int id)
        {
            await _articleService.ToggleEditorsChoiceAsync(id);
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> DeleteArticle(int id)
        {
            await _articleService.DeleteArticleAsync(id);
            TempData["SuccessMessage"] = "Article deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> ArchiveArticle(int id)
        {
            await _articleService.ArchiveArticleAsync(id);
            TempData["SuccessMessage"] = "Article archived successfully.";
            return RedirectToAction(nameof(Index));
        }

    }
}
