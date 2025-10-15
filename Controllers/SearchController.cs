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
                searchString is { Length: > 0 } s ? GetAllArticlesFilteredHeadlines(s) : GetAllArticles();

            IEnumerable<Article> articleList = await articles.ToListAsync();

            TempData["SearchString"] = searchString;

            return View(articleList);
        }

        // TODO: Move to ArticleManager or ArticleService
        private IQueryable<Article> GetAllArticles()
        {
            return _context.Articles
                .Include(a => a.Category);
        }

        private IQueryable<Article> GetAllArticlesFilteredHeadlines(string s)
        {
            return GetAllArticles()
                .Where(a => a.Headline.Contains(s));
        }
        //private IQueryable<Article> GetAllArticlesFiltered(string s)
        //{
        //    var articles = GetAllArticles();

        //    var filtered1 = articles.

        //    return GetAllArticles()
        //        .Where(a => a.Headline.Contains(s));
        //}



        // bool headline, bool summary, bool content
    }
}
