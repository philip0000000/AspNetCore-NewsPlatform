using Microsoft.AspNetCore.Mvc.Rendering;

namespace AFHP_NewsSite.ViewModels.Employee
{ 
    public class EditUserRoleVM
    {
        public string UserId { get; set; }
        public string Email { get; set; }
        public string FullName { get; set; }
        public string CurrentRole { get; set; }
        public string NewRole { get; set; }
        public List<SelectListItem> AvailableRoles { get; set; } = new();

    }

}
