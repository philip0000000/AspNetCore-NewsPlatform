using AFHP_NewsSite.Models;
using AFHP_NewsSite.ViewModels.Employee;

namespace AFHP_NewsSite.Services
{
    public class NewsletterTemplateService : INewsletterTemplateService
    {
        public string BuildWeeklyDigest(
            NewsletterSubscriptionEntity sub,
            UserDetailsVM? userDetails,
            List<Article> mostViewed,
            List<Article> mostLiked)
        {
            
            //var header = sub.Tier?.Equals("Premium", StringComparison.OrdinalIgnoreCase) == true
            //    ? "<h2 style='color:#00c380; text-align:center;'>🌟 Premium Weekly Digest</h2>"
            //    : "<h2 style='color:#0078d4; text-align:center;'>Weekly Digest</h2>";
            var header = "<h2 style='color:#0078d4; text-align:center;'>🌟 Weekly Digest</h2>";

            var greeting = userDetails != null
                ? $"<p>Hi <strong>{userDetails.FirstName ?? userDetails.UserName}</strong>,</p>"
                : "";

            var categoryIntro = $"<p>Here’s what’s trending in <strong>{sub.Category}</strong> this week:</p>";

            var viewedHtml = "<h4 style='color:#00c380;'>🔥 Most Viewed Articles</h4><ul>";
            foreach (var article in mostViewed.Take(3))
            {
                viewedHtml += $"<li><strong>{article.Headline}</strong><br/><span style='color:#555;'>{article.ContentSummary}</span></li>";
            }
            viewedHtml += "</ul>";

            var likedHtml = "<h4 style='color:#0078d4;'>❤️ Most Liked Articles</h4><ul>";
            foreach (var article in mostLiked.Take(3))
            {
                likedHtml += $"<li><strong>{article.Headline}</strong><br/><span style='color:#555;'>{article.ContentSummary}</span></li>";
            }
            likedHtml += "</ul>";

            var signature = "<p><strong><em>Warm regards,<br/>The AFHP News Team</em></strong></p>";

            var logo = @"<div style=""text-align:start; margin-bottom:20px;"">
                        <a href=""https://afhpnewssite.azurewebsites.net/"">
                       <img src=""https://afhpnewssite.azurewebsites.net/context/images/screenshot%202025-10-15%20103611.png"" 
                        alt=""AFHP News Logo"" 
                        style=""max-width:150px; height:auto;"" />
                       </a>
                       </div>
                        ";

            return $"{header}{greeting}{categoryIntro}{viewedHtml}{likedHtml}{signature}{logo}";
        }
    }
}
