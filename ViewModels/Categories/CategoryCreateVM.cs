namespace AFHP_NewsSite.ViewModels.Categories
{
    public class CategoryCreateVM
    {
        public string Name { get; set; } = string.Empty;   
        
        public string? Description { get; set; } // Added Description property
        public bool IsActive { get; set; } = true;
    }
}
