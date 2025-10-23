using AFHP_NewsSite.Models;

namespace AFHP_NewsSite.Services
{
    public interface IArticleService
    {
        Task<Article?> GetArticleByIdAsync(int id);
        Task<Article?> GetAndTrackArticleAsync(int id);
        Task<IEnumerable<Article>> GetAllArticlesAsync();
        Task<IEnumerable<Article>> GetArticlesByCategoryAsync(string categoryName);
        Task CreateArticleAsync(Article article);
        Task UpdateArticleAsync(Article article);
        Task DeleteArticleAsync(int id);

        IQueryable<Article> GetAllArticles();

        // Get all articles for one writer (used by WriterController)
        Task<IEnumerable<Article>> GetArticlesByWriterAsync(string userId);
        Task<Article?> GetAndTrackArticleBySlugAndIdAsync(string slug, int id);
    }
}


