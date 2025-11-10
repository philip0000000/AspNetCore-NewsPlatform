namespace AFHP_NewsSite.ViewModels.Categories
{
    public class CategoryListItemVM
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;

        public string? Description { get; set; } //Added Description property
        public bool IsActive { get; set; }

        public int ArticleCount { get; set; }


    }
}
