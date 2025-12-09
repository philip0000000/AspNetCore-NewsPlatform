using AFHP_NewsSite.Models;
using AFHP_NewsSite.Services;
using AFHP_NewsSite.Services.Storage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AFHP_NewsSite.Controllers
{
    [Authorize(Roles = "Writer")]
    public class WriterController : Controller
    {
        private readonly IArticleService _articles;
        private readonly UserManager<ApplicationUser> _users;
        private readonly ICategoryService _categories;
        private readonly IBlobStorageService _storage;

        // get logged in user id
        private string CurrentUserId => _users.GetUserId(User)!;

        public WriterController(IArticleService articles, UserManager<ApplicationUser> users, ICategoryService categories, IBlobStorageService storage)
        {
            _articles = articles;
            _users = users;
            _categories = categories;
            _storage = storage;
        }

        // show all articles for this writer
        public async Task<IActionResult> Index()
        {
            var myArticles = await _articles.GetArticlesByWriterAsync(CurrentUserId);
            return View(myArticles);
        }

        // delete draft article
        [Authorize(Policy = "Article.DeleteOwnDraft")]
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var (ok, err) = await _articles.DeleteDraftAsync(id, CurrentUserId);
            TempData[ok ? "Msg" : "Err"] = ok ? "Article deleted." : err ?? "Delete failed.";
            return RedirectToAction(nameof(Index));
        }

        // send draft to review
        [Authorize(Policy = "Article.SubmitForReview")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitForReview(int id)
        {
            var (ok, err) = await _articles.SubmitDraftForReviewAsync(id, CurrentUserId);
            TempData[ok ? "Msg" : "Err"] = ok ? "Draft submitted for review." : err ?? "Submit failed.";
            return RedirectToAction(nameof(Index));
        }

        // show create draft form
        [Authorize(Policy = "Article.Create")]
        [HttpGet]
        public IActionResult Create()
        {
            // load list of categories for dropdown
            ViewBag.Categories = new SelectList(_categories.GetAllCategories(), "Id", "Name");
            return View(new CreateArticleDto());
        }

        // save new draft
        [Authorize(Policy = "Article.Create")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateArticleDto dto, string redirectTo = "list")
        {
            // Validate image
            if (dto.ImageFile != null)
            {
                if (!IsValidFile(dto.ImageFile))
                {
                    ModelState.AddModelError("ImageFile", "Invalid file type or size.");
                    ViewBag.Categories = new SelectList(_categories.GetAllCategories(), "Id", "Name", dto.CategoryId);
                    return View(dto);
                }

                dto.ImageUrl = await _storage.UploadAsync(dto.ImageFile);
            }

            // Save draft in database via service
            var result = await _articles.CreateDraftAsync(CurrentUserId, dto);

            if (!result.Ok)
            {
                // Reload dropdown when validation fails
                ViewBag.Categories = new SelectList(_categories.GetAllCategories(), "Id", "Name", dto.CategoryId);
                ModelState.AddModelError(string.Empty, result.Error ?? "Unable to create draft.");
                return View(dto);
            }

            TempData["Msg"] = "Draft saved.";
            return RedirectToAction(nameof(Index));
        }

        // show edit draft form
        [Authorize(Policy = "Article.EditOwn")]
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var (a, err) = await _articles.GetDraftForEditAsync(id, CurrentUserId);
            if (a == null)
            {
                TempData["Err"] = err;
                return RedirectToAction(nameof(Index));
            }

            // pre-select category
            ViewBag.Categories = new SelectList(_categories.GetAllCategories(), "Id", "Name", a.CategoryId);
            ViewBag.ArticleId = a.Id;
            ViewBag.FeedbackNote = a.FeedbackNote; // Pass rejection feedback to the view

            var dto = new CreateArticleDto
            {
                Headline = a.Headline,
                ContentSummary = a.ContentSummary,
                Content = a.Content,
                ImageUrl = a.ImageUrl,
                CategoryId = a.CategoryId
            };

            return View(dto);
        }

        // save changes to draft
        [Authorize(Policy = "Article.EditOwn")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, CreateArticleDto dto)
        {
            // Load old draft (needed for image handling + feedback note)
            var (old, _) = await _articles.GetDraftForEditAsync(id, CurrentUserId);

            // If add a URL and did not upload a file
            // delete the image in storage for the article
            if (dto.ImageFile == null &&
                !string.IsNullOrWhiteSpace(old?.ImageUrl) &&
                !string.IsNullOrWhiteSpace(dto.ImageUrl) &&
                !old.ImageUrl.Equals(dto.ImageUrl, StringComparison.OrdinalIgnoreCase))
            {
                await _storage.DeleteAsync(old.ImageUrl);
            }

            // Handle uploaded image
            if (dto.ImageFile != null)
            {
                if (!IsValidFile(dto.ImageFile))
                {
                    ViewBag.Categories = new SelectList(_categories.GetAllCategories(), "Id", "Name", dto.CategoryId);
                    ViewBag.ArticleId = id;
                    ViewBag.FeedbackNote = old?.FeedbackNote;

                    ModelState.AddModelError("ImageFile", "Invalid file type or size.");
                    return View(dto);
                }

                // Remove old image if any
                if (!string.IsNullOrWhiteSpace(old?.ImageUrl))
                    await _storage.DeleteAsync(old.ImageUrl);

                // Upload new image
                dto.ImageUrl = await _storage.UploadAsync(dto.ImageFile);
            }
            // If no new file: keep old URL (service will use dto.ImageUrl)

            var (ok, err) = await _articles.UpdateDraftAsync(id, CurrentUserId, dto);

            // This runs when failed. Reload view data so the edit page shows correctly after a failed update.
            if (!ok)
            {
                ViewBag.Categories = new SelectList(_categories.GetAllCategories(), "Id", "Name", dto.CategoryId);
                ViewBag.ArticleId = id;

                // Keep feedback note if draft was previously rejected
                ViewBag.FeedbackNote = old?.FeedbackNote;

                ModelState.AddModelError(string.Empty, err ?? "Update failed.");
                return View(dto);
            }

            TempData["Msg"] = "Draft updated.";
            return RedirectToAction(nameof(Index));
        }

        private bool IsValidFile(IFormFile file)
        {
            var allowedFileTypes = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var fileExtension = Path.GetExtension(file.FileName).ToLower(); // Get the file extension

            // Check file type
            if (!allowedFileTypes.Contains(fileExtension))
                return false;

            // Check file size
            if (file.Length > 10 * 1024 * 1024) // max 10 MB
                return false;

            return true;
        }
    }
}
