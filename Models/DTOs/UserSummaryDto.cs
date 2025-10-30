using Microsoft.EntityFrameworkCore;

namespace AFHP_NewsSite.Models.DTOs
{
    [Keyless]
    public class UserSummaryDto
    {
        public string Id { get; set; } = default!;
        public string Email { get; set; } = default!;
        public string FullName { get; set; } = default!;
        public List<string> Roles { get; set; } = default!; // = new List<string>();
        public bool IsActive { get; set; } = true;
        public bool IsEmployee => Roles.Any(r => r == "Writer" || r == "Editor" || r == "Admin");
    }
}

