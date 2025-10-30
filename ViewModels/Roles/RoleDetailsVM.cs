namespace AFHP_NewsSite.ViewModels.Roles
{
    public class RoleDetailsVM
    {
        public string Id { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public string? Description { get; init; }
        public bool IsActive { get; init; }
        public DateTime? CreatedOn { get; init; }
        public DateTime? ModifiedOn { get; init; }
        public PagedResultVM<UserInRoleVM> Users { get; init; } = new();

    }
}
