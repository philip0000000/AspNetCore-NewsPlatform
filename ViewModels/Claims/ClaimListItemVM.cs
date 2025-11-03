namespace AFHP_NewsSite.ViewModels.Claims
{
    public class ClaimListItemVM
    {
        public Guid Id { get; set; }
        public string ClaimType { get; set; } = string.Empty;
        public string ClaimValue { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty; // User, Role, Both
        public string? Description { get; set; }
        public bool IsActive { get; set; }
    }
}

