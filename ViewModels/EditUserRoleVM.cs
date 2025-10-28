namespace AFHP_NewsSite.ViewModels
{ 
    public class EditUserRoleVM
    {
        public string UserId { get; set; }
        public string Email { get; set; }
        public string FullName { get; set; }
        public string CurrentRole { get; set; }
        public string NewRole { get; set; }
        public List<string> AvailableRoles { get; set; } = new();
    }

}
