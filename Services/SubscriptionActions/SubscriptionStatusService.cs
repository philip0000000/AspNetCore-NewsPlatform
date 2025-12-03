using AFHP_NewsSite.Data;
using AFHP_NewsSite.Models;
using Microsoft.EntityFrameworkCore;

namespace AFHP_NewsSite.Services.SubscriptionActions
{
    // NOTE:
    // This code assumes that only the last subscription created can have IsActive = true
    // If a subscription is beyond the Expires date it should be set to IsActive = false (updated daily?)
    // The grace period is the time between Payment.NextBilling and Subscription.Expires
    //   Expires is Initially set to NextBilling + 3(?) days
    // During and beyond the grace period if the user wants to subscribe again they will have to create a new subscription (new row in db)
    //   If subscribing again during the grace period, the previous subscription IsActive should be set to false

    public class SubscriptionStatusService : ISubscriptionStatusService
    {
        private readonly ApplicationDbContext _context;
        public SubscriptionStatusService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<Subscription>> GetUserSubscriptionsAsync(string userId)
        {
            return await _context.Subscriptions
                .Where(s => s.UserId == userId)
                .Include(s => s.SubscriptionType)
                .Include(s => s.Payment)
                .OrderByDescending(s => s.Created)
                .ToListAsync();
        }

        public async Task<bool> CanSubscribeAsync(string userId)
        {
            var subscriptions = await GetUserSubscriptionsAsync(userId);

            return CanSubscribe(subscriptions);
        }

        // subscriptions must be sorted .OrderByDescending(s => s.Created)
        public bool CanSubscribe(List<Subscription> subscriptions)
        {
            if (subscriptions.Count == 0)
                return true;

            var currentSubscription = subscriptions[0];
            if (!currentSubscription.IsActive)
                return true;

            var payment = currentSubscription.Payment;

            // Cancelled and in Grace period (since it is still active)
            return payment.Cancelled && payment.Expired;
        }

        public bool CanCancel(Subscription sub)
        {
            var payment = sub.Payment;

            // Not Cancelled and still in paid period (not expired)
            return sub.IsActive && sub.IsPaid && !payment.Cancelled && !payment.Expired;
        }

        public bool CanRenew(Subscription sub)
        {
            var payment = sub.Payment;

            // Cancelled and still in paid period (not expired)
            return sub.IsActive && sub.IsPaid && payment.Cancelled && !payment.Expired;
        }

        public async Task<bool> CanChangeSubscriptionAsync(string userId, string newPlan)
        {
            var subscriptions = await GetUserSubscriptionsAsync(userId);

            return CanChangeSubscription(subscriptions, newPlan);
        }

        public bool CanChangeSubscription(List<Subscription> subscriptions, string newPlan)
        {
            if (subscriptions.Count == 0)
                return false;

            var currentSubscription = subscriptions[0];
            if (!currentSubscription.IsActive)
                return false;

            // Can't change to the same plan
            if (currentSubscription.SubscriptionType.TypeName == newPlan)
                return false;

            var payment = currentSubscription.Payment;

            // Not Cancelled and in Grace period (since it is still active)
            return !(payment.Cancelled && payment.Expired);
        }
    }
}
