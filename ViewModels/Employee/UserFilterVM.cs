namespace AFHP_NewsSite.ViewModels.Employee
{
    public class UserListFilterVM
    {
        public string? Search { get; set; }
        public string? Role { get; set; }
        public bool? IsActive { get; set; }
        public int PageSize { get; set; } = 10;
    }

}
