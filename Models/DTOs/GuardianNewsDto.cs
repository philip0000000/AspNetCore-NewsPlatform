namespace AFHP_NewsSite.Models.DTOs
{
    // Root object for the Guardian API response
    public class GuardianNewsResponse
    {
        public GuardianResponse? response { get; set; }
    }

    // Holds the list of news items
    public class GuardianResponse
    {
        public List<GuardianResult>? results { get; set; }
    }

    // One news article from the API
    public class GuardianResult
    {
        public string webTitle { get; set; } = "";
        public string webUrl { get; set; } = "";
        public DateTime webPublicationDate { get; set; }
        public GuardianFields? fields { get; set; } // extra fields from API
    }

    // Optional summary text
    public class GuardianFields
    {
        public string trailText { get; set; } = ""; // short summary (HTML)
    }
}
