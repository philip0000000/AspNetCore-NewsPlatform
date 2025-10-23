using AFHP_NewsSite.Data;
using AFHP_NewsSite.Models;
using AFHP_NewsSite.Services;
using Microsoft.EntityFrameworkCore;


namespace AFHP_NewsSite.Services
{
    public class ArticleService : IArticleService
    {
        private readonly ApplicationDbContext _context;

        public ArticleService(ApplicationDbContext context)
        {
            _context = context;
        }

       
        public async Task<Article?> GetArticleByIdAsync(int id)
        {
            return await _context.Articles
                .Include(a => a.Category)
                .FirstOrDefaultAsync(a => a.Id == id);
        }

        public async Task<Article?> GetAndTrackArticleAsync(int id)
        {
            var article = await _context.Articles
                .Include(a => a.Category)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (article != null)
            {
                article.Views++;
                await _context.SaveChangesAsync();
            }

            return article;
        }

        public async Task<IEnumerable<Article>> GetAllArticlesAsync()
        {
            return await _context.Articles
                .Include(a => a.Category)
                .ToListAsync();
        }       

        public async Task<IEnumerable<Article>> GetArticlesByCategoryAsync(string categoryName)
        {
            return await _context.Articles
                .Include(a => a.Category)
                .Where(a => a.Category.Name == categoryName)
                .ToListAsync();
        }

        
        public async Task CreateArticleAsync(Article article)
        {
            _context.Articles.Add(article);
            await _context.SaveChangesAsync();
        }

        
        public async Task UpdateArticleAsync(Article article)
        {
            _context.Articles.Update(article);
            await _context.SaveChangesAsync();
        }

      
        public async Task DeleteArticleAsync(int id)
        {
            var article = await _context.Articles.FindAsync(id);
            if (article != null)
            {
                _context.Articles.Remove(article);
                await _context.SaveChangesAsync();
            }
        }


        public IQueryable<Article> GetAllArticles()
        {
            return _context.Articles;
        }

        // Get all articles written by one user (Writer)
        public async Task<IEnumerable<Article>> GetArticlesByWriterAsync(string userId)
        {
            // Include related data for category and status
            return await _context.Articles
                .Include(a => a.Category)
                .Include(a => a.ArticleStatus)
                // Only articles made by this writer
                .Where(a => a.AuthorId == userId)
                // Newest first
                .OrderByDescending(a => a.CreatedTime)
                .ToListAsync();
        }

        public async Task<Article?> GetAndTrackArticleBySlugAndIdAsync(string slug, int id)
        {
            if(string.IsNullOrWhiteSpace(slug) || id <= 0)
                return null;

            return await _context.Articles
                .Include(a => a.Category)
                .FirstOrDefaultAsync(a => a.Id == id && 
                a.Slug.ToLower() == slug.ToLower());
        }
    }
}
