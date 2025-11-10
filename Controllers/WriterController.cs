using AFHP_NewsSite.Models;
using AFHP_NewsSite.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

[Authorize(Roles = "Writer")]
public class WriterController : Controller
{
    private readonly IArticleService _articles;
    private readonly UserManager<ApplicationUser> _users;
    private readonly ICategoryService _categories;

    // get logged in user id
    private string CurrentUserId => _users.GetUserId(User)!;

    public WriterController(IArticleService articles, UserManager<ApplicationUser> users, ICategoryService categories)
    {
        _articles = articles;
        _users = users;
        _categories = categories;
    }

    // show all articles for this writer
    public async Task<IActionResult> Index()
    {
        var myArticles = await _articles.GetArticlesByWriterAsync(CurrentUserId);
        return View(myArticles);
    }

    // delete draft article
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var (ok, err) = await _articles.DeleteDraftAsync(id, CurrentUserId);
        TempData[ok ? "Msg" : "Err"] = ok ? "Article deleted." : err ?? "Delete failed.";
        return RedirectToAction(nameof(Index));
    }

    // send draft to review
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitForReview(int id)
    {
        var (ok, err) = await _articles.SubmitDraftForReviewAsync(id, CurrentUserId);
        TempData[ok ? "Msg" : "Err"] = ok ? "Draft submitted for review." : err ?? "Submit failed.";
        return RedirectToAction(nameof(Index));
    }

    // show create draft form
    [HttpGet]
    public IActionResult Create()
    {
        // load list of categories for dropdown
        ViewBag.Categories = new SelectList(_categories.GetAllCategories(), "Id", "Name");
        return View(new CreateArticleDto());
    }

    // save new draft
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateArticleDto dto, string redirectTo = "list")
    {
        var result = await _articles.CreateDraftAsync(CurrentUserId, dto);

        if (!result.Ok)
        {
            // reload dropdown when validation fails
            ViewBag.Categories = new SelectList(_categories.GetAllCategories(), "Id", "Name", dto.CategoryId);
            ModelState.AddModelError(string.Empty, result.Error ?? "Unable to create draft.");
            return View(dto);
        }

        TempData["Msg"] = "Draft saved.";
        return redirectTo == "new" ? RedirectToAction(nameof(Create)) : RedirectToAction(nameof(Index));
    }

    // show edit draft form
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
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CreateArticleDto dto)
    {
        var (ok, err) = await _articles.UpdateDraftAsync(id, CurrentUserId, dto);

        if (!ok)
        {
            ViewBag.Categories = new SelectList(_categories.GetAllCategories(), "Id", "Name", dto.CategoryId);
            ViewBag.ArticleId = id;

            // fetch note so it still shows after a validation error
            var (a2, _) = await _articles.GetDraftForEditAsync(id, CurrentUserId);
            ViewBag.FeedbackNote = a2?.FeedbackNote;

            ModelState.AddModelError(string.Empty, err ?? "Update failed.");
            return View(dto);
        }

        TempData["Msg"] = "Draft updated.";
        return RedirectToAction(nameof(Index));
    }
}
