using AFHP_NewsSite.Models;
using System.Linq;

namespace AFHP_NewsSite.Services
{
    public interface IArticleService
    {
        Task<Article?> GetArticleByIdAsync(int id);
        Task<Article?> GetAndTrackArticleAsync(int id);
        Task<IEnumerable<Article>> GetAllArticlesAsync();
        Task<IEnumerable<Article>> GetArticlesByCategoryAsync(string categoryName);
        Task<IEnumerable<Article>> GetArticlesByStatusAsync(string status);
        Task PublishArticleAsync(int id);
        Task UpdateArticleStatusAsync(Article article, int status);
        Task ApproveArticleAsync(int id);
        Task RejectArticleAsync(int id, string? note = null);
        Task AddFeedbackAsync(int id, string note);
        Task ArchiveArticleAsync(int id);
        Task DeleteArticleAsync(int id);
        Task ToggleEditorsChoiceAsync(int id);
        Task CreateArticleAsync(Article article);
        Task UpdateArticleAsync(Article article);

        // Get all articles for one writer (used by WriterController)
        Task<IEnumerable<Article>> GetArticlesByWriterAsync(string userId);
        Task<Article?> GetAndTrackArticleBySlugAndIdAsync(string slug, int id);

        // Used by SearchController
        IQueryable<Article> GetAllPublishedArticlesFiltered(string s, bool headline, bool summary, bool content, bool archived);

        // Used by ArticleController
        IQueryable<Article> GetAllArticles();
        IQueryable<Article> GetAllArticlesFiltered(string s, bool headline, bool summary, bool content);
        List<ArticleStatus> GetAllArticleStatuses();

        // Writer workflow
        Task<(bool Ok, int? NewId, string? Error)> CreateDraftAsync(string userId, CreateArticleDto dto);
        Task<(Article? Draft, string? Error)> GetDraftForEditAsync(int id, string userId);
        Task<(bool Ok, string? Error)> UpdateDraftAsync(int id, string userId, CreateArticleDto dto);
        Task<(bool Ok, string? Error)> SubmitDraftForReviewAsync(int id, string userId);
        Task<(bool Ok, string? Error)> DeleteDraftAsync(int id, string userId);

        // For handling likes on articles
        Task<bool> ToggleLikeAsync(int articleId, string userId);
        Task<bool> HasUserLikedAsync(int articleId, string userId);
        int CountLikes(int articleId);
    }
}


