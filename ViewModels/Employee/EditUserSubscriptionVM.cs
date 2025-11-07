namespace AFHP_NewsSite.ViewModels.Employee
{
    public class EditUserSubscriptionVM
    {
        public string UserId { get; set; }
        public string Email { get; set; }
        public string FullName { get; set; }
        public List<Models.Subscription?> Subscriptions { get; set; }
        public Models.Subscription? LatestSub { get; set; }
    }
}
