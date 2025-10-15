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
        public async Task<IActionResult> Index(string? searchString)
        {
            IQueryable<Article> articles =
                searchString is { Length: > 0 } s ? GetAllArticlesFiltered(s, true, true, false) : GetAllPublishedArticles();

            IEnumerable<Article> articleList = await articles.ToListAsync();

            TempData["SearchString"] = searchString;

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

        private IQueryable<Article> GetAllArticlesFilteredHeadlines(string s)
        {
            return GetAllPublishedArticles()
                .Where(a => a.Headline.Contains(s));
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
