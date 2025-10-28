namespace AFHP_NewsSite.Models.DTOs
{

    public class ArticleDto
    {
        public int Id { get; set; }
        public string Headline { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime Created { get; set; }
        public DateTime? Published { get; set; }
        public bool IsEditorChoice { get; set; }
    }

}
