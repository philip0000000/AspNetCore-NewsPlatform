using AFHP_NewsSite.Data;
using AFHP_NewsSite.Models;
using AFHP_NewsSite.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace AFHP_NewsSite.Controllers
{
    public class SearchController : Controller
    {
        private const int ARTICLES_MAX_COUNT = 50;

        private readonly ApplicationDbContext _context;

        public SearchController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            string? searchString,
            bool? searchHeadlines,
            bool? searchSummary,
            bool? searchContent,
            bool? searchArchived)
        {
            var categoriesSelectList = await GetAllCategories()
               .Select(c => new SelectListItem(c.Name, c.Id.ToString())).ToListAsync();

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
                    Articles = GetAllPublishedArticles(false),

                    CategoriesSelectList = categoriesSelectList
                };

                return View(defaultViewModel);
            }

            bool headlines = searchHeadlines ?? true;
            bool summary = searchSummary ?? false;
            bool content = searchContent ?? false;
            bool archived = searchArchived ?? false;

            IQueryable<Article> articles =
                searchString is { Length: > 0 } s ? GetAllArticlesFiltered(s, headlines, summary, content, archived) : GetAllPublishedArticles(false);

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

                CategoriesSelectList = categoriesSelectList
            };

            return View(viewModel);
        }

        // TODO: Move to ArticleManager or ArticleService
        private IQueryable<Article> GetAllPublishedArticles(bool archived)
        {
            return _context.Articles
                .Include(a => a.ArticleStatus)
                .Where(a => a.ArticleStatus.StatusName == "Published" || (archived && a.ArticleStatus.StatusName == "Archived"))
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

        private IQueryable<Category> GetAllCategories()
        {
            return _context.Categories;
        }
    }
}
