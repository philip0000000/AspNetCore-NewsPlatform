namespace AFHP_NewsSite.ViewModels.Subscription
{
    public class SubscriptionListFilterVM
    {
        public string? Search { get; set; }

        public bool? IsActive { get; set; }

        public int PageNumber { get; set; } = 1;

        public int PageSize { get; set; } = 10;
    }
}
