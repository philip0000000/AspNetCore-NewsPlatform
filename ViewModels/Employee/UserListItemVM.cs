namespace AFHP_NewsSite.ViewModels.Employee
{
    public class UserListItemVM
    {
            public string Id { get; set; }
            public string Email { get; set; } = string.Empty;
            public string UserName { get; set; } = string.Empty;
            public string? FirstName { get; set; }
            public string? LastName { get; set; }          
            public bool IsActive { get; set; }
            public bool EmailConfirmed { get; set; }
            public DateTime? RegistrationDate { get; set; }
            public string? Role { get; set; }




    }
}

