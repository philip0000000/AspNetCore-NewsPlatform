namespace AFHP_NewsSite.ViewModels.Roles
{
    public class RoleListItemVM
    {
        public string Id { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public string? Description { get; init; }
        public bool IsActive { get; init; }
        public DateTime? CreatedOn { get; init; }

        public List<string> Claims { get; init; } = new();
    }
}
