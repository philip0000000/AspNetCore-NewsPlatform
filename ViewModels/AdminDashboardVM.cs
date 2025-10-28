using AFHP_NewsSite.Models.DTOs;

namespace AFHP_NewsSite.ViewModels
{
    public class AdminDashboardVM
    {
        public List<UserSummaryDto> Users { get; set; }
        public SubscriptionStatsDto SubscriptionStats { get; set; }
        public List<ArticleDto> RecentArticles { get; set; }
    }
}

