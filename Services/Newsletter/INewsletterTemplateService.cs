using AFHP_NewsSite.Models;
using AFHP_NewsSite.ViewModels.Employee;

namespace AFHP_NewsSite.Services.Newsletter
{
    public interface INewsletterTemplateService
    {
       
        string BuildWeeklyDigest(
            NewsletterSubscriptionEntity subscription,
            UserDetailsVM? userDetails,
            List<Article> mostViewed,
            List<Article> mostLiked);

       
    }
}
