namespace AFHP_NewsSite.ViewModels.API
{
    // One news item shown on the page
    public class BusinessNewsItemVM
    {
        public string Title { get; set; } = "";
        public string Summary { get; set; } = "";
        public string Url { get; set; } = "";       // link to full article
        public DateTime Published { get; set; }
    }

    // View model for the business news page
    public class BusinessNewsVM
    {
        public List<BusinessNewsItemVM> Items { get; set; } = new(); // list of news
        public string? Error { get; set; }                           // optional error text
    }
}
