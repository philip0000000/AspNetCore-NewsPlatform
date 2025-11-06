using System.ComponentModel.DataAnnotations;

namespace AFHP_NewsSite.ViewModels.Roles
{
    public class RoleClaimsEditVM
    {
        [Required(ErrorMessage = "Invalid Role.")]
        public string RoleId { get; set; }

        [Display(Name = "Role Name")]
        public string RoleName { get; set; } = string.Empty;

        // Only claims from Category = Role or Both (and active)
        public List<RoleClaimCheckboxItem> Claims { get; set; } = new();
    }
}
