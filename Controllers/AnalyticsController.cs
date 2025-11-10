using AFHP_NewsSite.Models;
using AFHP_NewsSite.Services;
using AFHP_NewsSite.Services.Interfaces;
using AFHP_NewsSite.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace AFHP_NewsSite.Controllers
{
    public class analyticsController : Controller
    {
        private readonly IAnalyticsService _analyticsService;
        public analyticsController(IAnalyticsService analyticsService)
        {
            _analyticsService = analyticsService;
        }

        public async Task<IActionResult> Index()
        {
            int articleViews = await _analyticsService.GetTotalViewsAsync();
            int articleLikes = await _analyticsService.GetTotalLikesAsync();
            int articlesPublished = await _analyticsService.GetTotalPublishedArticlesAsync();
            List<Article> mostViewedArticles = await _analyticsService.GetMostViewedArticlesAsync();
            List<Article> mostLikedArticles = await _analyticsService.GetMostLikedArticlesAsync();
            List<Article> recentlyPublishedArticles = await _analyticsService.GetRecentlyPublishedArticlesAsync();
            List<TopWriterVM> topWriters = await _analyticsService.GetTopWriters();
            SubscriptionStatsVM articlePerAuthor = await _analyticsService.GetArticlesPerAuthorAsync();
            SubscriptionStatsVM articlePerCategory = await _analyticsService.GetArticlesPerCategoryAsync();
            int pendingArticlesTotal = await _analyticsService.GetPendingArticlesTotal();
            int publishedArticlesTotal = await _analyticsService.GetPublishedArticlesTotal();
            int draftArticlesTotal = await _analyticsService.GetDraftArticlesTotal();

            var analytics = new AnalyticsViewModel
            {
                ArticleViews = articleViews,
                ArticleLikes = articleLikes,
                ArticlesPublished = articlesPublished,
                MostViewedArticles = mostViewedArticles,
                MostLikedArticles = mostLikedArticles,
                RecentlyPublishedArticles = recentlyPublishedArticles,
                TopWriters = topWriters,
                ArticlePerAuthor = articlePerAuthor,
                ArticlePerCategory = articlePerCategory,
                PendingArticlesTotal = pendingArticlesTotal,
                PublishedArticlesTotal = publishedArticlesTotal,
                DraftArticlesTotal = draftArticlesTotal
            };
            
            return View(analytics);
        }
    }
}
