using AFHP_NewsSite.Models;

namespace AFHP_NewsSite.Repository
{
    public interface ISubscriptionRepository
    {
        Task<List<Subscription>> GetAllAsync();
        Task<Subscription?> GetByIdAsync(int id);
        Task<List<Subscription>> GetByUserIdAsync(string userId);
        Task AddAsync(Subscription subscription);
        Task UpdateAsync(Subscription subscription);
        Task DeleteAsync(int id);
    }

}
