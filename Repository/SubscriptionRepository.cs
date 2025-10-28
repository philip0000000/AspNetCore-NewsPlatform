using AFHP_NewsSite.Data;
using AFHP_NewsSite.Models;
using Microsoft.EntityFrameworkCore;

namespace AFHP_NewsSite.Repository
{
   
    public class SubscriptionRepository : ISubscriptionRepository
    {
        private readonly ApplicationDbContext _context;

        public SubscriptionRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<Subscription>> GetAllAsync()
        {
            return await _context.Subscriptions
                .Include(s => s.SubscriptionType)
                .Include(s => s.User)
                .ToListAsync();
        }

        public async Task<Subscription?> GetByIdAsync(int id)
        {
            return await _context.Subscriptions
                .Include(s => s.SubscriptionType)
                .Include(s => s.User)
                .FirstOrDefaultAsync(s => s.Id == id);
        }

        public async Task<List<Subscription>> GetByUserIdAsync(string userId)
        {
            return await _context.Subscriptions
                .Include(s => s.SubscriptionType)
                .Where(s => s.UserId == userId)
                .ToListAsync();
        }

        public async Task AddAsync(Subscription subscription)
        {
            _context.Subscriptions.Add(subscription);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(Subscription subscription)
        {
            _context.Subscriptions.Update(subscription);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var subscription = await _context.Subscriptions.FindAsync(id);
            if (subscription != null)
            {
                _context.Subscriptions.Remove(subscription);
                await _context.SaveChangesAsync();
            }
        }

        Task<List<Subscription>> ISubscriptionRepository.GetAllAsync()
        {
            throw new NotImplementedException();
        }

        Task<Subscription?> ISubscriptionRepository.GetByIdAsync(int id)
        {
            throw new NotImplementedException();
        }

        Task<List<Subscription>> ISubscriptionRepository.GetByUserIdAsync(string userId)
        {
            throw new NotImplementedException();
        }

        //public Task AddAsync(Subscription subscription)
        //{
        //    throw new NotImplementedException();
        //}

        //public Task UpdateAsync(Subscription subscription)
        //{
        //    throw new NotImplementedException();
        //}
    }

}
