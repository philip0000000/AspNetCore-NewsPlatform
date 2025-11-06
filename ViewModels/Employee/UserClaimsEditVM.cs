using System.ComponentModel.DataAnnotations;

namespace AFHP_NewsSite.ViewModels.Employee
{
    public class UserClaimsEditVM
    {
        [Required(ErrorMessage="Invalid user")]
        public string UserId { get; set; } = string.Empty;

        [Display(Name="User Name")]
        public string UserName { get; set; } = string.Empty;

        [Display(Name="Name")]
        public string FullName { get; set; } = string.Empty;

        //Only claims that can be assigned to users (Category="User","Both","Subscription") and IsActive=true
        public List<UserClaimCheckboxItem> Claims { get; set; } = new();
    }
}
