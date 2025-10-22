using AFHP_NewsSite.Models;
using AFHP_NewsSite.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AFHP_NewsSite.Controllers
{
    [Authorize(Roles = "Writer")]
    public class WriterController : Controller
    {
        private readonly IArticleService _articles;
        private readonly UserManager<ApplicationUser> _users;
        private string CurrentUserId => _users.GetUserId(User); // Get logged-in user ID

        public WriterController(IArticleService articles, UserManager<ApplicationUser> users)
        {
            _articles = articles;
            _users = users;
        }

        // Show user articles in a table
        public async Task<IActionResult> Index()
        {
            // Get articles that belong to this writer
            var myArticles = await _articles.GetArticlesByWriterAsync(CurrentUserId);

            // Send data to view
            return View(myArticles);
        }

        // DELETE

        // Delete the article
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var art = await _articles.GetArticleByIdAsync(id);
            if (art == null)
                return NotFound();
            if (art.AuthorId != CurrentUserId)
                return Forbid();

            try
            {
                await _articles.DeleteArticleAsync(id);
                TempData["Msg"] = "Article deleted.";
            }
            catch
            {
                TempData["Err"] = "Delete failed.";
            }

            return RedirectToAction(nameof(Index));
        }

        // STUBS
        [HttpGet]
        public IActionResult Create()
        {
            // TODO
            return Content("This feature is not yet implemented.");
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            // TODO
            return Content("This feature is not yet implemented.");
        }
    }
}
