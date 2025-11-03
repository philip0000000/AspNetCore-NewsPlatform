using Microsoft.AspNetCore.Identity;

namespace AFHP_NewsSite.Models
{
    // Custom role with extra fields (string key, matches ApplicationUser)
    public class ApplicationRole : IdentityRole
    {
        public string? Description { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime? CreatedOn { get; set; }
        public DateTime? ModifiedOn { get; set; }
    }
}
