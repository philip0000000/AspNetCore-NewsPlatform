using AFHP_NewsSite.Data;
using AFHP_NewsSite.Models;
using AFHP_NewsSite.Services;
using Microsoft.EntityFrameworkCore;
using System.Security.Policy;
using System.Text.RegularExpressions;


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
                .Include(a => a.ArticleStatus) // Remove if this affects other queries. Needed so writer edit/submit status checks work.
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
                .Where(a => a.ArticleStatus.StatusName == ArticleStatusIds.Published)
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
            {
                article.PublishedTime = DateTime.UtcNow;
                await UpdateArticleStatusAsync(article, 4);
            }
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
                .Include(a => a.ArticleStatus)
                .FirstOrDefaultAsync(a => a.Id == id && 
                a.Slug.ToLower() == slug.ToLower());
        }

        // Used by Search Controller

        private IQueryable<Article> GetAllPublishedArticles(bool includeArchived)
        {
            return _context.Articles
                .Include(a => a.ArticleStatus)
                .Where(a =>
                    a.ArticleStatus.StatusName == ArticleStatusIds.Published ||
                    (includeArchived && a.ArticleStatus.StatusName == ArticleStatusIds.Archived))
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

        public async Task<(bool Ok, int? NewId, string? Error)> CreateDraftAsync(string userId, CreateArticleDto dto)
        {
            // check if category exists
            if (!await _context.Categories.AnyAsync(c => c.Id == dto.CategoryId))
                return (false, null, "Select a valid category.");

            var now = DateTime.UtcNow;
            // get status id for "Draft"
            var draftId = _context.ArticleStatuses.Single(s => s.StatusName == ArticleStatusIds.Draft).Id;

            // make a simple slug based on headline
            string MakeSlug(string s)
            {
                var baseStr = string.IsNullOrWhiteSpace(s) ? "draft" : s.Trim().ToLowerInvariant();
                baseStr = Regex.Replace(baseStr, @"[^a-z0-9\s-]", "");
                baseStr = Regex.Replace(baseStr, @"\s+", "-").Trim('-');
                return $"{baseStr}-{now:yyyyMMddHHmmss}";
            }

            // create article
            var a = new Article
            {
                AuthorId = userId,
                CreatedTime = now,
                LastEditedTime = now,
                Slug = MakeSlug(dto.Headline),
                Headline = dto.Headline,
                ContentSummary = dto.ContentSummary,
                Content = dto.Content,
                ImageUrl = dto.ImageUrl,
                CategoryId = dto.CategoryId,
                ArticleStatusId = draftId,
                IsEditorChoice = false
            };

            _context.Articles.Add(a);
            await _context.SaveChangesAsync();
            return (true, a.Id, null);
        }

        public async Task<(Article? Draft, string? Error)> GetDraftForEditAsync(int id, string userId)
        {
            // find article
            var a = await _context.Articles.FirstOrDefaultAsync(x => x.Id == id && x.AuthorId == userId);
            if (a == null) return (null, "Not found.");

            // allow edit if Draft OR Rejected (Draft (1) or Rejected (6))
            if (a.ArticleStatusId != 1 && a.ArticleStatusId != 6)
                return (null, "This article cannot be edited now.");

            return (a, null);
        }

        public async Task<(bool Ok, string? Error)> UpdateDraftAsync(int id, string userId, CreateArticleDto dto)
        {
            // load article and check if editable
            var (a, err) = await GetDraftForEditAsync(id, userId);
            if (a == null) return (false, err);

            // check category
            if (!await _context.Categories.AnyAsync(c => c.Id == dto.CategoryId))
                return (false, "Select a valid category.");

            // update fields
            a.Headline = dto.Headline;
            a.ContentSummary = dto.ContentSummary;
            a.Content = dto.Content;
            a.ImageUrl = dto.ImageUrl;
            a.CategoryId = dto.CategoryId;
            // if it was rejected, move back to draft
            if (a.ArticleStatusId == 6) // Rejected
            {
                var draftId = _context.ArticleStatuses
                    .Single(s => s.StatusName == ArticleStatusIds.Draft)
                    .Id;

                a.ArticleStatusId = draftId;
                a.FeedbackNote = null; // old rejection note no longer valid
            }
            a.LastEditedTime = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return (true, null);
        }

        public async Task<(bool Ok, string? Error)> SubmitDraftForReviewAsync(int id, string userId)
        {
            // Validate ownership + ensure article is a Draft
            var (a, err) = await GetDraftForEditAsync(id, userId);
            if (a == null) return (false, err);

            // only pure Draft can be submitted
            var draftId = _context.ArticleStatuses
                .Single(s => s.StatusName == ArticleStatusIds.Draft)
                .Id;

            if (a.ArticleStatusId != draftId)
                return (false, "Only drafts can be submitted for review.");

            // Change status to 'Review'
            //var reviewId = 2; // Review           // Old version (hard-coded id)
            var reviewId = _context.ArticleStatuses // Get status id by name to avoid magic numbers
                .Single(s => s.StatusName == ArticleStatusIds.Review)
                .Id;

            a.ArticleStatusId = reviewId;
            a.FeedbackNote = null; // clear the rejection feedback
            a.LastEditedTime = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return (true, null); // Successfully submitted for review
        }

        public async Task<(bool Ok, string? Error)> DeleteDraftAsync(int id, string userId)
        {
            // Validate ownership + ensure article is a Draft
            var (a, err) = await GetDraftForEditAsync(id, userId);
            if (a == null) return (false, err);

            // Safe to delete (user owns the draft and it's not submitted/published)
            _context.Articles.Remove(a);
            await _context.SaveChangesAsync();

            // Status successful
            return (true, null);
        }

        public async Task<bool> ToggleLikeAsync(int articleId, string userId)
        {
            // Check if user already liked it
            var like = await _context.ArticleLikes
                .FirstOrDefaultAsync(x => x.ArticleId == articleId && x.UserId == userId);

            if (like != null)
                _context.ArticleLikes.Remove(like);
            else
                _context.ArticleLikes.Add(new ArticleLike { ArticleId = articleId, UserId = userId });

            // Save changes for ArticleLike table
            await _context.SaveChangesAsync();

            // Now get the real count
            var newCount = await _context.ArticleLikes
                .CountAsync(x => x.ArticleId == articleId);

            // Update Article.Likes so UI and Admin sort stays correct
            var article = await _context.Articles.FindAsync(articleId);
            if (article != null)
            {
                article.Likes = newCount;
                await _context.SaveChangesAsync();
            }

            return true;
        }

        public async Task<bool> HasUserLikedAsync(int articleId, string userId)
        {
            // Check if user has a like "row in the db" for this article
            return await _context.ArticleLikes
                .AnyAsync(x => x.ArticleId == articleId && x.UserId == userId);
        }

        public int CountLikes(int articleId)
        {
            // Count how many "rows" belong to this article
            return _context.ArticleLikes.Count(x => x.ArticleId == articleId);
        }

        /// <summary>
        /// Recalculates like counters for all articles.
        /// Real like values come from the ArticleLikes table.
        /// This method updates the cached Likes field on each article,
        /// so sorting and admin views stay correct.
        /// Use this after bulk changes, seeds, or data fixes.
        /// </summary>
        /// <returns>Number of articles that were updated.</returns>
        public async Task<int> RebuildAllLikeCountersAsync()
        {
            // Get all articles with their IDs
            var articles = await _context.Articles.ToListAsync();

            foreach (var article in articles)
            {
                // Count likes for this article (real source)
                var count = await _context.ArticleLikes
                    .CountAsync(x => x.ArticleId == article.Id);

                // Update cached field
                article.Likes = count;
            }

            // Save all changes in one write
            await _context.SaveChangesAsync();

            return articles.Count; // number of updated articles
        }
    }
}
