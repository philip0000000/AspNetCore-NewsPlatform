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
        public async Task<IActionResult> Index(string? searchString, bool? searchHeadlines, bool? searchSummary, bool? searchContent)
        {
            bool headlines = searchHeadlines ?? true;
            bool summary = searchSummary ?? false;
            bool content = searchContent ?? false;

            IQueryable<Article> articles =
                searchString is { Length: > 0 } s ? GetAllArticlesFiltered(s, headlines, summary, content) : GetAllPublishedArticles();

            IEnumerable<Article> articleList = await articles.ToListAsync();

            TempData["SearchString"] = searchString;
            TempData["SearchHeadlines"] = headlines;
            TempData["SearchSummary"] = summary;
            TempData["SearchContent"] = content;

            return View(articleList);
        }

        // TODO: Move to ArticleManager or ArticleService
        private IQueryable<Article> GetAllPublishedArticles()
        {
            return _context.Articles
                .Include(a => a.ArticleStatus)
                .Where(a => a.ArticleStatus.StatusName == "Published")
                .Include(a => a.Category)
                .OrderByDescending(a => a.PublishedTime);
        }

        private IQueryable<Article> GetAllArticlesFiltered(string s, bool headline, bool summary, bool content)
        {
            var articles = GetAllPublishedArticles();

            return articles
                .Where(a => 
                (headline && a.Headline.Contains(s)) ||
                (summary && a.ContentSummary.Contains(s)) ||
                (content && a.Content.Contains(s)));
        }
    }
}
