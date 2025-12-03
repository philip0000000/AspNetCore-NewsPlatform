using AFHP_NewsSite.Models;
using AFHP_NewsSite.ViewModels.Subscription;

namespace AFHP_NewsSite.Services.SubscriptionActions
{
    public interface ISubscriptionService
    {
        // Queries
        Task<IReadOnlyList<SubscriptionListItemVM>> GetAllAsync();
        Task<SubscriptionDetailsItemVM?> GetDetailsAsync(int id);
        Task<SubscriptionEditVM?> GetByIdForEditAsync(int id);

        // Commands
        Task<bool> CreateAsync(SubscriptionCreateVM model);
        Task<bool> UpdateAsync(SubscriptionEditVM model);

        Task<(bool Success, string Message)> SoftDeleteAsync(int id);
        Task<(bool Success, string Message)> RestoreAsync(int id);


        // New methods for claim assignment

        //Add Upgarde Task
        //Task<(bool IsSuccessful, string StatusMessage)> AssignClaimToUserWithSubscriptionAsync(string userId, string subscriptionType);

        //New method to assign both claim and reader role
        Task<(bool IsSuccessful, string StatusMessage)> AssignClaimAndReaderRoleAsync(string userId, string subscriptionTypeName);


        //TO DO
        //Task<(bool Success, string Message)> RemoveSubscriptionFromUserAsync(string userId);

        Task<SubscriptionType?> GetSubscriptionTypeAsync(string typeName);
    }

}

