namespace AFHP_NewsSite.ViewModels
{
    public class UserSubscriptionsFilterVM
    {
        public string? Search { get; set; }

        public string? Type { get; set; }

        public bool? IsActive { get; set; }

        public int PageNumber { get; set; } = 1;

        public int PageSize { get; set; } = 10;
    }
}
