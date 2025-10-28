namespace AFHP_NewsSite.Models.DTOs
{
    public class UserSummaryDto
    {
        public string Id { get; set; }
        public string Email { get; set; }
        public string FullName { get; set; } = string.Empty;
        public List<string> Roles { get; set; } = new List<string>();
        public bool IsActive { get; set; } = true;
        public bool IsEmployee => Roles.Any(r => r == "Writer" || r == "Editor" || r == "Admin");
    }
}

