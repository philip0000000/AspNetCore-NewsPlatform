using AFHP_NewsSite.Models.DTOs;

namespace AFHP_NewsSite.Services.Interfaces
{
    public interface IAdminOperationsService
    {
        Task<List<UserSummaryDto>> GetAllUsersAsync();
        Task<bool> UpdateUserRoleAsync(string userId, string newRole);
        Task<bool> CreateEmployeeAsync(string email, string password, string role, string firstName, string lastName);
        Task<SubscriptionStatsDto> GetSubscriptionStatsAsync();
        //Task<SiteAnalyticsDto> GetSiteAnalyticsAsync();
        Task<List<ArticleDto>> GetAllArticlesAsync(bool includeArchived = false);
        Task TriggerNewsletterAsync();
        Task TriggerArchiveAsync();
        Task TriggerImageResizeAsync();
        Task<UserSummaryDto?> GetUserByIdAsync(string userId);
        Task<bool> ToggleUserStatusAsync(string userId);
        Task<bool> DeleteUserAsync(string userId);
    }
}
