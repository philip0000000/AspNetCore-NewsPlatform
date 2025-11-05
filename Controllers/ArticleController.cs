using AFHP_NewsSite.Models;
using AFHP_NewsSite.Services;
using AFHP_NewsSite.ViewModels;
using AFHP_NewsSite.ViewModels.Articles;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace AFHP_NewsSite.Controllers
{
    public class ArticleController : Controller
    {
        private readonly IArticleService _articleService;
        private readonly ICategoryService _categoryService;

        public ArticleController(
            IArticleService articleService,
            ICategoryService categoryService)
        {
            _articleService = articleService;
            _categoryService = categoryService;
        }

        // Admin Dashboard

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> Index(string? search, string? selectedCategory, string? selectedStatus, int pageNumber = 1, int pageSize = 10)
        {
            var queryArticles = !string.IsNullOrWhiteSpace(search) ?
                _articleService.GetAllArticlesFiltered(search, true, true, false) :
                _articleService.GetAllArticles();

            bool category = !string.IsNullOrWhiteSpace(selectedCategory);
            bool status = !string.IsNullOrWhiteSpace(selectedStatus);
            if (category)
                queryArticles = queryArticles.Where(a => a.Category.Name.Equals(selectedCategory));
            if (status)
                queryArticles = queryArticles.Where(a => a.ArticleStatus.StatusName.Equals(selectedStatus));

            var totalCount = await queryArticles.CountAsync();
            var articles = await queryArticles
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.CategoriesList = _categoryService.GetAllCategories()
               .Select(c => new SelectListItem(c.Name, c.Name, selectedCategory == c.Name)).ToList();
            ViewBag.StatusList = _articleService.GetAllArticleStatuses()
               .Select(ast => new SelectListItem(ast.StatusName, ast.StatusName, selectedStatus == ast.StatusName)).ToList();

            ViewBag.Filter = new ArticleListFilterVM
            {
                Search = search,
                SelectedCategory = selectedCategory,
                SelectedStatus = selectedStatus,
                PageSize = pageSize
            };

            var viewModel = new PagedResultVM<Article>
            {
                Items = articles,
                TotalCount = totalCount,
                PageNumber = pageNumber,
                PageSize = pageSize
            };

            return View(viewModel);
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