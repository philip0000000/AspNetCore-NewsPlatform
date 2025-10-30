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

        // Rough logic how this works right now
        // A user can only have one IsActive = true subscription
        //   And if there is an active one, it will always be the last one created
        // If a subscription is beyond the Expires date it should be set to IsActive = false (updated daily?)
        // The grace period is the time between Payment.NextBilling and Subscription.Expires
        //   Expires is Initially set to NextBilling + 3(?) days
        // A user can Cancel or Renew an active subscription if IsPaid = true & now < NextBilling
        //   If cancelled no more payments should be charged, but subscription is still active until it expires
        // During and beyond the grace period if the user wants to subscribe again it will have to create a new subscription (new row in db)
        //   IsActive must be set to false for the previous one, if subscribing during grace period
        // It should be possible to downgrade (and get refunded or credited?) or upgrade immediately, if now < NextBilling.
        //   Stripe: can just update the paymentId with another and it will handle refund/charge accordingly
        // If subscription is not cancelled and IsPaid = false the status will have to be checked with payment processor daily
        //   new subscription: for 3(?) days? renewals: during grace period. After that IsActive should be set to false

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
