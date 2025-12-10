using AFHP_NewsSite.Models;
using AFHP_NewsSite.Services;
using AFHP_NewsSite.Services.AI;
using AFHP_NewsSite.ViewModels;
using AFHP_NewsSite.ViewModels.Articles;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace AFHP_NewsSite.Controllers
{
    public class ArticleController : Controller
    {
        private readonly IArticleService _articleService;
        private readonly ICategoryService _categoryService;
        private readonly ITranslationService _translationService;

        public ArticleController(
            IArticleService articleService,
            ICategoryService categoryService,
            ITranslationService translationService)
        {
            _articleService = articleService;
            _categoryService = categoryService;
            _translationService = translationService;
        }

        // Admin Dashboard

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> Index(
            string? search, string? selectedCategory, string? selectedStatus,
            int? sortColumn, bool? sortOrder,
            int pageNumber = 1, int pageSize = 10)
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

            // Sort by columns
            ViewBag.SortOrder = new bool[10]; // Default false
            ViewBag.SortedColumn = sortColumn ?? 4; // Default "Created" column
            sortOrder = sortOrder ?? false; // TODO: Fix this?
            if (sortColumn != null)
                queryArticles = SortColumn(queryArticles, (int)sortColumn, (bool)sortOrder);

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
        public async Task<IActionResult> ArticleDetails(string slug, int id, string? language)
        {
            if (string.IsNullOrWhiteSpace(slug) || id <= 0)
                return BadRequest("Missing or invalid article slug or ID.");

            var article = await _articleService.GetAndTrackArticleBySlugAndIdAsync(slug, id);
            if (article == null)
                return NotFound();

            if (!User.Identity.IsAuthenticated)
                return View("PreviewArticle", article);

            //bool hasSubscription = User.HasClaim("Subscription", "Active");
            bool hasSubscription = User.Claims.Any(c => c.Type == "Subscription"); //Updated 

            bool hasPrivilegedRole = User.IsInRole("Admin") || User.IsInRole("Editor") || User.IsInRole("Writer");

            // Check if the current user has already liked this article
            string userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value!;
            ViewBag.HasLiked = await _articleService.HasUserLikedAsync(id, userId);

            if (hasSubscription || hasPrivilegedRole)
            {
                // Basic Subscription
                var languages = new List<(string Name, string Code)>() { ("Swedish", "sv") };

                // Premium
                if (User.HasClaim("Subscription", "Premium"))
                    languages = new List<(string Name, string Code)>()
                    {
                        ("Danish", "da"),
                        ("Finnish", "fi"),
                        ("French", "fr"),
                        ("German", "de"),
                        ("Italian", "it"),
                        ("Norwegian", "nb"),
                        ("Spanish", "es"),
                        ("Swedish", "sv"),
                    };

                // Premium Plus
                if (hasPrivilegedRole || User.HasClaim("Subscription", "Premium Plus"))
                    languages = _translationService.Languages; // Get all languages

                // Get selected language from Session
                if (language.IsNullOrEmpty())
                    language = HttpContext.Session.GetString("Language");
                else
                {
                    if (language == "en") // Default
                    {
                        language = null;
                        HttpContext.Session.Remove("Language");
                    }
                    else
                        HttpContext.Session.SetString("Language", language!);
                }
                ViewBag.Language = language;

                ViewBag.LanguagesList = languages
                    .Select(l => new SelectListItem
                    {
                        Text = l.Name,
                        Value = l.Code,
                        Selected = l.Code == language
                    })
                    .ToList();

                if (language != null && languages.Any(l => l.Code == language))
                {
                    var inputList = new List<string>() { article.Headline, article.ContentSummary, article.Content };
                    var translations = await _translationService.TranslateAsync(inputList, language);

                    article.Headline = translations[0];
                    article.ContentSummary = translations[1];
                    article.Content = translations[2];
                }
             
                return View("FullArticle", article);
            }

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

        private IQueryable<Article> SortColumn(IQueryable<Article> articles, int column, bool order)
        {
            if (column > ViewBag.SortOrder.Length)
                return articles;

            order = !order;
            ViewBag.SortOrder[column] = order;

            var stringColumn = new[] { 
                "Headline", "Author", "Category", "Status",
                "CreatedTime", "LastEditedTime", "PublishedTime",
                "Views", "Likes", "IsEditorChoice"
            }[column];

            articles = column switch
            {
                1 => order ?
                  articles.OrderBy(a => a.Author.FirstName).ThenBy(a => a.Author.LastName) :
                  articles.OrderByDescending(a => a.Author.FirstName).ThenByDescending(a => a.Author.LastName),

                2 => order ?
                  articles.OrderBy(a => a.Category.Name) :
                  articles.OrderByDescending(a => a.Category.Name),

                3 => order ?
                  articles.OrderBy(a => a.ArticleStatus.StatusName) :
                  articles.OrderByDescending(a => a.ArticleStatus.StatusName),

                0 or >= 4 and <= 8 => order ?
                  articles.OrderBy(a => EF.Property<object>(a, stringColumn)) :
                  articles.OrderByDescending(a => EF.Property<object>(a, stringColumn)),

                9 => order ? 
                  articles.OrderBy(a => a.IsEditorChoice ? "Yes" : "No") :
                  articles.OrderByDescending(a => a.IsEditorChoice ? "Yes" : "No"),
            };

            return articles;
        }

        // Add or remove a like for the article (AJAX only)
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LikeAjax(int id)
        {
            // Get logged-in user ID
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (userId == null)
                return Unauthorized();

            // Toggle like and retrieve new state (true = liked, false = unliked)
            var nowLiked = await _articleService.ToggleLikeAsync(id, userId);

            // Recalculate new like count
            var newLikeCount = _articleService.CountLikes(id);

            // Return both new like state AND updated counter
            return Json(new
            {
                likes = newLikeCount,
                hasLiked = nowLiked
            });
        }
    }
}
