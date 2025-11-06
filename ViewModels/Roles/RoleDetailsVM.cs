namespace AFHP_NewsSite.ViewModels.Roles
{
    public class RoleDetailsVM
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool IsActive { get; set; }
        public DateTime? CreatedOn { get; set; }
        public DateTime? ModifiedOn { get; set; }
        public PagedResultVM<UserInRoleVM> Users { get; set; } = new();

        // Assigned role claims, e.g., "Permission: ViewUsers"
        public List<string> Claims { get; set; } = new();

    }
}
