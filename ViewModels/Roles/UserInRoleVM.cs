namespace AFHP_NewsSite.ViewModels.Roles
{
    public class UserInRoleVM
    {
        public string Id { get; init; } = string.Empty;
        public string Email { get; init; } = null!;
        public string? PhoneNumber { get; init; }
        public string? FirstName { get; init; }
        public string? LastName { get; init; }
        public bool IsActive { get; init; }
    }
}

