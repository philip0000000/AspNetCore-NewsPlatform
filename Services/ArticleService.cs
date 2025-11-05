using AFHP_NewsSite.Data;
using AFHP_NewsSite.Models;
using AFHP_NewsSite.Services;
using Microsoft.EntityFrameworkCore;
using System.Security.Policy;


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
                .Include(a => a.Author)
                .FirstOrDefaultAsync(a => a.Id == id);
        }

        public async Task<Article?> GetAndTrackArticleAsync(int id)
        {
            var article = await _context.Articles
                .Include(a => a.Category)
                .Include(a => a.Author)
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
                .Include(a => a.ArticleStatus)
                .Include(a => a.Author)
                .OrderByDescending(a=> a.CreatedTime)
                .ToListAsync();
        }

        public async Task<IEnumerable<Article>> GetArticlesByCategoryAsync(string categoryName)
        {
            return await _context.Articles
                .Include(a => a.Category)
                .Include(a => a.ArticleStatus)
                .Where(a => a.Category.Name == categoryName)
                .Where(a => a.ArticleStatus.StatusName == "Published")
                .Include(a => a.Author)
                .OrderByDescending(a=> a.CreatedTime)
                .ToListAsync();
        }

        public async Task<IEnumerable<Article>> GetArticlesByStatusAsync(string status)
        {
            return await _context.Articles
                .Include(a => a.ArticleStatus)
                .Include(a=>a.Category)
                .Include(a => a.Author)
                .Where(a => a.ArticleStatus.StatusName== status)
                .OrderByDescending(a => a.CreatedTime)
                .ToListAsync();
        }

        public async Task CreateArticleAsync(Article article)
        {
            _context.Articles.Add(article);
            await _context.SaveChangesAsync();
        }
        public async Task UpdateArticleStatusAsync(Article article, int status)
        {
            article.ArticleStatusId = status;
            _context.Articles.Update(article);
            await _context.SaveChangesAsync();
        }

        public async Task ApproveArticleAsync(int id)
        {
            var article = await GetArticleByIdAsync(id);
            if (article != null)
                await UpdateArticleStatusAsync(article, 3);
        }

        public async Task RejectArticleAsync(int id, string? note = null)
        {
            var article = await GetArticleByIdAsync(id);
            if (article == null) throw new Exception("Article not found");

            article.FeedbackNote = note;
            await UpdateArticleStatusAsync(article, 6);
        }

        public async Task UpdateArticleAsync(Article article)
        {
            _context.Articles.Update(article);
            await _context.SaveChangesAsync();
        }

        public async Task AddFeedbackAsync(int id, string note)
        {
            var article = await GetArticleByIdAsync(id);
            if (article == null) return;
            
            article.FeedbackNote = note;
            await _context.SaveChangesAsync();
        }
        public async Task PublishArticleAsync(int id)
        {
            var article = await GetArticleByIdAsync(id);
            if (article != null)
                await UpdateArticleStatusAsync(article, 4);
        }

        public async Task ArchiveArticleAsync(int id)
        {
            var article = await GetArticleByIdAsync(id);
            if (article != null)  //(article.ArticleStatus.StatusName == "published" || article.ArticleStatus.StatusName == "Approved"))
                await UpdateArticleStatusAsync(article, 5);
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

        public async Task ToggleEditorsChoiceAsync(int id)
        {
            var article = await GetArticleByIdAsync(id);
            if (article == null) return;

            if (article.IsEditorChoice == true)
                article.IsEditorChoice =false;
            else
                article.IsEditorChoice = true;
            await _context.SaveChangesAsync();
        }        

        // Get all articles written by one user (Writer)
        public async Task<IEnumerable<Article>> GetArticlesByWriterAsync(string userId)
        {
            // Include related data for category and status
            return await _context.Articles
                .Include(a => a.Category)
                .Include(a => a.ArticleStatus)
                .Include(a => a.Author)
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
                .Include(a => a.Author)
                .FirstOrDefaultAsync(a => a.Id == id && 
                a.Slug.ToLower() == slug.ToLower());
        }

        // Used by Search Controller

        private IQueryable<Article> GetAllPublishedArticles(bool includeArchived)
        {
            return _context.Articles
                .Include(a => a.ArticleStatus)
                .Where(a => a.ArticleStatus.StatusName == "Published" || (includeArchived && a.ArticleStatus.StatusName == "Archived"))
                .Include(a => a.Category)
                .OrderByDescending(a => a.PublishedTime);
        }

        public IQueryable<Article> GetAllPublishedArticlesFiltered(string s, bool headline, bool summary, bool content, bool archived)
        {
            var articles = GetAllPublishedArticles(archived);

            return articles
                .Where(a =>
                (headline && a.Headline.Contains(s)) ||
                (summary && a.ContentSummary.Contains(s)) ||
                (content && a.Content.Contains(s)));
        }

        // Used by ArticleController

        public IQueryable<Article> GetAllArticles()
        {
            return _context.Articles
                .Include(a => a.Category)
                .Include(a => a.ArticleStatus)
                .Include(a => a.Author)
                .OrderByDescending(a => a.CreatedTime);
        }

        public IQueryable<Article> GetAllArticlesFiltered(string s, bool headline, bool summary, bool content)
        {
            return GetAllArticles()
                .Where(a =>
                (headline && a.Headline.Contains(s)) ||
                (summary && a.ContentSummary.Contains(s)) ||
                (content && a.Content.Contains(s)));
        }
        public List<ArticleStatus> GetAllArticleStatuses()
        {
            return _context.ArticleStatuses
                .OrderBy(ast => ast.StatusName)
                .ToList();
        }
    }
}
