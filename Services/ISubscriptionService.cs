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

        //// Soft delete instead of hard delete
        //Task<bool> SoftDeleteAsync(int id);

        //// Optional: restore a previously soft-deleted plan
        //Task<bool> RestoreAsync(int id);
    }
}
