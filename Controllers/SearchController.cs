using AFHP_NewsSite.Data;
using AFHP_NewsSite.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace AFHP_NewsSite.Controllers
{
    public class SearchController : Controller
    {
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
            bool headlines = searchHeadlines ?? true;
            bool summary = searchSummary ?? false;
            bool content = searchContent ?? false;
            bool archived = searchArchived ?? false;

            IQueryable<Article> articles =
                searchString is { Length: > 0 } s ? GetAllArticlesFiltered(s, headlines, summary, content, archived) : GetAllPublishedArticles(false);

            IEnumerable<Article> articleList = await articles.ToListAsync();

            TempData["SearchString"] = searchString;
            TempData["SearchHeadlines"] = headlines;
            TempData["SearchSummary"] = summary;
            TempData["SearchContent"] = content;
            TempData["SearchArchived"] = archived;

            return View(articleList);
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
    }
}
