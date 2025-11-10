namespace AFHP_NewsSite.Models.DTOs
{
    public class UserSubscriptionsDto
    {
        public ApplicationUser User { get; set; }
        public Subscription? LatestSub { get; set; }
    }
}
