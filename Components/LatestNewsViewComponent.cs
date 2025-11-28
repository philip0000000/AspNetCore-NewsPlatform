using AFHP_NewsSite.Data;
using AFHP_NewsSite.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AFHP_NewsSite.Components
{
    public class LatestNewsViewComponent: ViewComponent
    {
        private readonly ApplicationDbContext _context;

        public LatestNewsViewComponent(ApplicationDbContext context)
        {
            _context = context;   
        }

        public IViewComponentResult Invoke()
        {
            var news = GetLatestNews();
            return View(news);
        }

        private IEnumerable<Article> GetLatestNews()
        {
            var result = _context.Articles
                .Include(a => a.Category)
                .Where(a => a.ArticleStatusId == 4)
                .OrderByDescending(a => a.PublishedTime)
                .Take(5)
                .ToList();
            return result;
        }
    }
}
