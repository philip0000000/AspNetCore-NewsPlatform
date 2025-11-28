using AFHP_NewsSite.Data;
using AFHP_NewsSite.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AFHP_NewsSite.Components
{
    public class EditorsChoiceViewComponent: ViewComponent
    {
        private readonly ApplicationDbContext _context;

        public EditorsChoiceViewComponent(ApplicationDbContext context)
        {
            _context = context;
        }

        public IViewComponentResult Invoke()
        {
            var news = GetEditorChoice();
            return View(news);
        }

        private IEnumerable<Article> GetEditorChoice()
        {
            var result = _context.Articles
                .Include(a => a.Category)
                .Where(a => a.ArticleStatusId == 4 && a.IsEditorChoice)
                .ToList();
            return result;
        }
    }
}
