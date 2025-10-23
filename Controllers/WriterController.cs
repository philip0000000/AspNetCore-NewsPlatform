using AFHP_NewsSite.Models;
using AFHP_NewsSite.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Stripe;

namespace AFHP_NewsSite.Controllers
{
    [Authorize(Roles = "Writer")]
    public class WriterController : Controller
    {
        private readonly IArticleService _articles;
        private readonly UserManager<ApplicationUser> _users;
        private readonly ICategoryService _categories;
        private string CurrentUserId => _users.GetUserId(User); // Get logged-in user ID

        public WriterController(IArticleService articles, UserManager<ApplicationUser> users, ICategoryService categories)
        {
            _articles = articles;
            _users = users;
            _categories = categories;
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

        [HttpGet]
        public IActionResult Create()
        {
            return View(new CreateArticleDto());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateArticleDto dto, string redirectTo = "list")
        {
            if (!ModelState.IsValid)
            {
                return View(dto);
            }

            try
            {
                var article = new Article
                {
                    Headline = dto.Headline,
                    ContentSummary = dto.ContentSummary,
                    Content = dto.Content,
                    ImageUrl = dto.ImageUrl, // optional, can be null or empty
                    CategoryId = dto.CategoryId,
                    AuthorId = CurrentUserId
                };

                await _articles.CreateArticleAsync(article);

                TempData["successMessage"] = "Article created successfully";

                return redirectTo == "new"
                    ? RedirectToAction("Create", "Writer")
                    : RedirectToAction("Index", "Writer");
            }
            catch (Exception)
            {
                TempData["errorMessage"] = "An error occurred while saving the article.";
                return View(dto);
            }
        }


        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            // TODO
            return Content("This feature is not yet implemented.");
        }
    }
}
