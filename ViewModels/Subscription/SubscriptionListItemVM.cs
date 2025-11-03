namespace AFHP_NewsSite.ViewModels.Subscription
{
    public class SubscriptionListItemVM
    {
        public int Id { get; set; }

        public string TypeName { get; set; } = string.Empty;

        public string? Description { get; set; }

        public decimal Price { get; set; }

        public bool IsActive { get; set; }

        public DateTime? CreatedOn { get; set; }
        public int UserCount { get; set; }
    }
}
