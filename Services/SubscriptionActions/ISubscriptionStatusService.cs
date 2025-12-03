using AFHP_NewsSite.Models;

namespace AFHP_NewsSite.Services.SubscriptionActions
{
    public interface ISubscriptionStatusService
    {
        Task<List<Subscription>> GetUserSubscriptionsAsync(string userId);

        Task<bool> CanSubscribeAsync(string userId);

        bool CanSubscribe(List<Subscription> subscriptions);

        public bool CanCancel(Subscription sub);

        public bool CanRenew(Subscription sub);

        Task<bool> CanChangeSubscriptionAsync(string userId, string newPlan);

        bool CanChangeSubscription(List<Subscription> subscriptions, string newPlan);
    }
}
