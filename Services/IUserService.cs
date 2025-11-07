using AFHP_NewsSite.Models.DTOs;
using AFHP_NewsSite.ViewModels;
using AFHP_NewsSite.ViewModels.Employee;
using Microsoft.AspNetCore.Identity;
using System.Threading.Tasks;


namespace AFHP_NewsSite.Services
{
    public interface IUserService
    {

        // User identity and profile
       
        Task<PagedResultVM<UserListItemVM>> GetUsersAsync(UserListFilterVM filter);//Move it to user service
        Task<UserDetailsVM?> GetUserDetailsAsync(string userId);
        Task<UserSummaryDto?> GetUserByIdAsync(string userId);
        Task<bool> CreateUserAsync(string email, string password, string role, string firstName, string lastName);
        Task<bool> UpdateUserAsync(EditUserVM model);
        Task<bool> DeleteUserAsync(string userId);
        Task<bool> ToggleUserStatusAsync(string userId);

        // Role management
        Task<bool> UpdateUserRoleAsync(string userId, string newRole);

        // New methods for Claim management
        Task<UserClaimsEditVM?> GetUserClaimsForEditAsync(string userId);
        Task<IdentityResult> UpdateClaimsAsync(string userId, IEnumerable<Guid> selectedClaimIds);

        // Subscription management
        Task<EditUserSubscriptionVM?> GetUserSubscriptionsAsync(string userId);
        Task UpdateSubscriptionAsync(Models.Subscription subscription);
    }
}


