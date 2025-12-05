namespace AFHP_NewsSite.Models.Config
{
    // Holds settings for the business news API
    public class BusinessNewsConfig
    {
        public string BaseUrl { get; set; } = "";
        public string Section { get; set; } = "";
        public string ApiKey { get; set; } = "";
        public string Fields { get; set; } = "";
    }
}
