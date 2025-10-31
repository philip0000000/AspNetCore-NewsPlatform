using AFHP_NewsSite.Data;
using Microsoft.EntityFrameworkCore;

namespace AFHP_NewsSite.Services
{
    public class SubscriptionStatusService
    {
        ApplicationDbContext _context;
        public SubscriptionStatusService(ApplicationDbContext context)
        {
            _context = context;
        }

        // NOTE:
        // This code assumes that only the last subscription created can have IsActive = true
        // If a subscription is beyond the Expires date it should be set to IsActive = false (updated daily?)
        // The grace period is the time between Payment.NextBilling and Subscription.Expires
        //   Expires is Initially set to NextBilling + 3(?) days
        // During and beyond the grace period if the user wants to subscribe again it will have to create a new subscription (new row in db)
        //   If subscribing again during the grace period, the previous subscription IsActive should be set to false
        public async Task<bool> CanSubscribe(string userId)
        {
            var subscriptions = await _context.Subscriptions
                .Include(s => s.Payment)
                .Where(s => s.UserId == userId)
                .OrderByDescending(s => s.Created)
                .ToListAsync();

            if (subscriptions.Count == 0)
                return true;

            var currentSubscription = subscriptions[0];
            if (!currentSubscription.IsActive)
                return true;

            var payment = currentSubscription.Payment;

            // Cancelled and in Grace period (since it is still active)
            return payment.Cancelled && payment.Expired;
        }
    }
}
