using AFHP_NewsSite.Models;
using AFHP_NewsSite.Models.DTOs;
using AFHP_NewsSite.ViewModels;

namespace AFHP_NewsSite.Services.Interfaces
{
    public interface IAdminOperationsService
    {
        
        // User filtering for dashboards or reports
        Task<PagedResultVM<UserSummaryDto>> GetFilteredUsersAsync(
            string? search, string? role, bool? isActive,
            int sortColumn, bool sortOrder, Func<IQueryable<ApplicationUser>, int, bool, IQueryable<ApplicationUser>> sortFunc,
            int pageNumber, int pageSize); //Move it to user service
        Task<PagedResultVM<UserSummaryDto>> GetAllUsersAsync(int pageNumber, int pageSize); //Move it to user service

        // Analytics and statistics
        Task<SubscriptionStatsDto> GetSubscriptionStatsAsync();
        //Task<SiteAnalyticsDto> GetSiteAnalyticsAsync();

        // Content management
        Task<List<ArticleDto>> GetAllArticlesAsync(bool includeArchived = false);

        // Subscription statistics charts
        Task<SubscriptionStatsVM> GetSubsByTypeStatsAsync();
        Task<SubscriptionStatsVM> GetSubsRevenueByTypeStatsAsync();
        Task<SubscriptionStatsVM> GetSubsByMonthStatsAsync(int year);

        // User Subscriptions management
        Task<PagedResultVM<UserSubscriptionsDto>> GetFilteredUsersWithSubscriptionsAsync(
            string? search, string? type, bool? hasActiveSub,
            int sortColumn, bool sortOrder, Func<IQueryable<UserSubscriptionsDto>, int, bool, IQueryable<UserSubscriptionsDto>> sortFunc,
            int pageNumber, int pageSize);

        Task<List<SubscriptionType>> GetSubscriptionTypesAsync();
    }
}
