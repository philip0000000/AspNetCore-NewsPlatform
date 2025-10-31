namespace AFHP_NewsSite.ViewModels.Employee
{
    public class EditUserVM
    {
        public string UserId { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public bool IsActive { get; set; }

        // New property to control subscription status
        public bool StopSubscription { get; set; } = false;
    }


}
