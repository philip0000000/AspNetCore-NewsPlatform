namespace AFHP_NewsSite.ViewModels.Roles
{
    public class RoleListFilterVM
    {
        public string? Search { get; set; }      // name/description
        public bool? IsActive { get; set; }
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 5;
    }
}
