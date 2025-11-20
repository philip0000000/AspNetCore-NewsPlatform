using AFHP_NewsSite.Models;

namespace AFHP_NewsSite.ViewModels
{
    public class NewsletterPreviewVM
    {
        public string Tier { get; set; }= "Basic";
        public string Category { get; set; } = "Local";
        public string? FirstName { get; set; }
        public string? UserName { get; set; }
        public string HtmlContent { get; set; } = string.Empty;

        public List<Article> MostViewedArticles { get; set; } = new();
        public List<Article> MostLikedArticles { get; set; } = new();
    }


}

