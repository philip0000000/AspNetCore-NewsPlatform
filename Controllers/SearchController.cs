using AFHP_NewsSite.Data;
using AFHP_NewsSite.Models;
using AFHP_NewsSite.Services;
using AFHP_NewsSite.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace AFHP_NewsSite.Controllers
{
    public class SearchController : Controller
    {
        private const int ARTICLES_MAX_COUNT = 50; // NOTE: Increase?

        private readonly ApplicationDbContext _context;
        private readonly IArticleService _articleService;

        public SearchController(ApplicationDbContext context, IArticleService articleService)
        {
            _context = context;
            _articleService = articleService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            string? searchString,
            bool? searchHeadlines,
            bool? searchSummary,
            bool? searchContent,
            bool? searchArchived,
            string? searchCategory,
            string? searchDateRange)
        {
            // NOTE: If no searchString apply other filters anyway?
            // TODO: Reset search button? Or x icon inside input field?

            string selectedCategory = (searchString == null ? "" : searchCategory) ?? ""; // If no searchString reset Category
            var categoriesSelectList = GetAllCategories()
               .Select(c => new SelectListItem(c.Name, c.Id.ToString(), selectedCategory == c.Id.ToString())).ToList();

            string selectedDateRange = (searchString == null ? "" : searchDateRange) ?? ""; // If no searchString reset DateRange
            var dateRangeSelectList = GetDateSelectList(selectedDateRange);

            // If no searchString use default values
            if (searchString == null)
            {
                var defaultViewModel = new SearchVM
                {
                    SearchString = "",
                    SearchHeadlines = true,
                    SearchSummary = false,
                    SearchContent = false,
                    SearchArchived = false,
                    ArticlesMaxCount = ARTICLES_MAX_COUNT,
                    // Articles = GetAllPublishedArticles(false),

                    CategoriesSelectList = categoriesSelectList,
                    DateRangeSelectList = dateRangeSelectList
                };

                return View(defaultViewModel);
            }

            // Missing value means it is false 
            bool headlines = searchHeadlines ?? false;
            bool summary = searchSummary ?? false;
            bool content = searchContent ?? false;
            bool archived = searchArchived ?? false;

            // Get either Filtered articles or non filtered latest articles
            IQueryable<Article> articles =
                searchString is { Length: > 0 } s ? GetAllArticlesFiltered(s, headlines, summary, content, archived) : GetAllPublishedArticles(false);

            // Filter by Category
            if (selectedCategory != "" && int.TryParse(selectedCategory, out int categoryId) && await ExistsCategoryAsync(categoryId))
                    articles = articles.Where(a => a.Category.Id == categoryId);

            // Filter by DateRange
            if (selectedDateRange != "" && int.TryParse(selectedDateRange, out int days))
            {
                // DateTime.Now is local time, .Date sets hours to 00:00
                var date = DateTime.Now.Date.ToUniversalTime().AddDays(-int.Min(days, 180));
                if (days <= 180)
                    articles = articles.Where(a => a.PublishedTime >= date);
                else
                    articles = articles.Where(a => a.PublishedTime < date);
            }

            IEnumerable<Article> articleList = await articles.Take(ARTICLES_MAX_COUNT).ToListAsync();

            SearchVM viewModel = new SearchVM
            {
                SearchString = searchString,
                SearchHeadlines = headlines,
                SearchSummary = summary,
                SearchContent = content,
                SearchArchived = archived,
                ArticlesMaxCount = ARTICLES_MAX_COUNT,
                Articles = articleList,

                CategoriesSelectList = categoriesSelectList,
                DateRangeSelectList = dateRangeSelectList
            };

            return View(viewModel);
        }

        private List<SelectListItem> GetDateSelectList(string selected)
        {
            return new List<SelectListItem> {
                new SelectListItem("Today", "0", "0" == selected),
                new SelectListItem("Within 7 days", "7", "7" == selected),
                new SelectListItem("Within 30 days", "30", "30" == selected),
                new SelectListItem("Within 180 days", "180", "180" == selected),
                new SelectListItem("Older than 180 days", "181", "181" == selected)
            };
        }

        // TODO: Move to ArticleManager or ArticleService?

        private IQueryable<Article> GetAllPublishedArticles(bool includeArchived)
        {
            return _articleService.GetAllArticles()
                .Include(a => a.ArticleStatus)
                .Where(a => a.ArticleStatus.StatusName == "Published" || (includeArchived && a.ArticleStatus.StatusName == "Archived"))
                .Include(a => a.Category)
                .OrderByDescending(a => a.PublishedTime);
        }

        private IQueryable<Article> GetAllArticlesFiltered(string s, bool headline, bool summary, bool content, bool archived)
        {
            var articles = GetAllPublishedArticles(archived);

            return articles
                .Where(a => 
                (headline && a.Headline.Contains(s)) ||
                (summary && a.ContentSummary.Contains(s)) ||
                (content && a.Content.Contains(s)));
        }

        // Move to CategoryManager or CategoryService

        private IEnumerable<Category> GetAllCategories() =>
            _context.Categories;

        private async Task<bool> ExistsCategoryAsync(int id) =>
           await _context.Categories.AnyAsync(c => c.Id == id);
    }
}
