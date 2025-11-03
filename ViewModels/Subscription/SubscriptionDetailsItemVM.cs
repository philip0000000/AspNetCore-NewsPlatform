namespace AFHP_NewsSite.ViewModels.Subscription
{
    public class SubscriptionDetailsItemVM
    {
        public int Id { get; set; }

        public string TypeName { get; set; } = string.Empty;

        public string? Description { get; set; }

        public decimal Price { get; set; }

        public bool IsActive { get; set; }

        public DateTime? CreatedOn { get; set; }

        public int UserCount { get; set; }

        // Optional: list of users assigned to this subscription
        public List<string> AssignedUsers { get; set; } = new();
    }
}
