using Microsoft.EntityFrameworkCore;

namespace AFHP_NewsSite.Models.DTOs
{
    [Keyless] 
    public class UserSummaryDto
    {
        public string Id { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        public DateTime RegistrationDate { get; set; }

        public List<string> Roles { get; set; } = new();

        public bool IsActive { get; set; } = true;

        public bool IsEmployee =>
            Roles.Any(role => role == "Writer" || role == "Editor" || role == "Admin");

        public string DisplayName =>
            string.IsNullOrWhiteSpace(FullName) ? Email : FullName;
    }

}

