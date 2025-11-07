using AFHP_NewsSite.ViewModels.Subscription;

namespace AFHP_NewsSite.Services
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
        //Task<(bool Success, string Message)> AssignSubscriptionToUserAsync(string userId, string subscriptionType);
        Task<(bool Success, string Message)> RemoveSubscriptionFromUserAsync(string userId);
    }

}

