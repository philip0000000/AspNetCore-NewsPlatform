using AFHP_NewsSite.Data;
using AFHP_NewsSite.Models;
using AFHP_NewsSite.Services;
using AFHP_NewsSite.ViewModels;
using Elfie.Serialization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Net;
using System.Text;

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
            // TODO: Reset search button? Or x icon inside input field?

            string selectedCategory = (searchString == null ? "" : searchCategory) ?? ""; // If no searchString reset Category
            var categoriesSelectList = GetAllCategories()
               .Select(c => new SelectListItem(c.Name, c.Id.ToString(), selectedCategory == c.Id.ToString())).ToList();

            string selectedDateRange = (searchString == null ? "" : searchDateRange) ?? ""; // If no searchString reset DateRange
            var dateRangeSelectList = GetDateSelectList(selectedDateRange);

            // If no searchString use default values
            if (searchString.IsNullOrEmpty())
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

            // TODO: Only Subscribed User or in a Role can search content and archived
            if (!(User.HasClaim("Subscription", "Active") ||
                 User.IsInRole("Admin") || User.IsInRole("Editor") || User.IsInRole("Writer")))
            {
                content = false;
                archived = false;
            }

            // Filter by headline/summary/content/archived
            IQueryable<Article> articles = GetAllArticlesFiltered(searchString!, headlines, summary, content, archived);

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

            // Highlight (<mark>) search string in Headline and/or Summary
            if (headlines || summary)
            {
                foreach (var article in articleList)
                {
                    if (headlines)
                        article.Headline = HighlightSearchString(article.Headline, searchString!);
                    if (summary)
                        article.ContentSummary = HighlightSearchString(article.ContentSummary, searchString!);
                }
            }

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

        // Highlight search string using <mark></mark>
        // Needs to be properly Html encoded since it is displayed as HtmlRaw() in _SearchArtilePartial
        //   Also the reason regular expression is not used, to be able to search special characters
        private string HighlightSearchString(string s, string search)
        {
            var result = new StringBuilder();
            int p = 0;
            int index = s.IndexOf(search, p, StringComparison.OrdinalIgnoreCase);
            while (index >= 0)
            {
                result.Append(WebUtility.HtmlEncode(s.Substring(p, index - p)));
                string encoded = WebUtility.HtmlEncode(s.Substring(index, search.Length));
                result.Append($"<mark class='p-0'>{encoded}</mark>");
                p = index + search.Length;
                index = s.IndexOf(search, p, StringComparison.OrdinalIgnoreCase);
            }
            
            result.Append(WebUtility.HtmlEncode(s.Substring(p)));

            return result.ToString();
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
