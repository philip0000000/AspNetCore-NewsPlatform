using AFHP_NewsSite.Data;
using AFHP_NewsSite.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AFHP_NewsSite.Components
{
    public class MostPopularViewComponent: ViewComponent
    {
        private readonly ApplicationDbContext _context;

        public MostPopularViewComponent(ApplicationDbContext context)
        {
            _context = context;  
        }
        public IViewComponentResult Invoke()
        {
            var news = GetMostPopular();
            return View(news);
        }

        private IEnumerable<Article> GetMostPopular()
        {
            var result = _context.Articles
                .Include(a=>a.Category)
                .Where(a=>a.ArticleStatusId == 4)
                .OrderByDescending(a=>a.Views)
                .Take(5).ToList();
            return result;
        }
    }
}
