using System.ComponentModel.DataAnnotations;

namespace AFHP_NewsSite.ViewModels.Employee
{
    public class UserListFilterVM
    {
       
        public string? Role { get; set; }

        public List<string> Roles { get; set; } = new();

        [Display(Name = "Search")]
        [StringLength(100, ErrorMessage = "Search text cannot exceed 100 characters.")]
        public string? Search { get; set; } // Search by Email/UserName/First/Last
        [Display(Name = "Active Status")]
        public bool? IsActive { get; set; } // All/Active/Inactive
        [Display(Name = "Email Confirmation")]
        public bool? EmailConfirmed { get; set; } // All/Confirmed/Unconfirmed
        [Display(Name = "Page Number")]
        [Range(1, int.MaxValue, ErrorMessage = "Page number must be 1 or greater.")]
        public int PageNumber { get; set; } = 1; // Default page number
        [Display(Name = "Page Size")]
        [Range(1, 100, ErrorMessage = "Page size must be between 1 and 100.")]
        public int PageSize { get; set; } = 5; // Default page size


    }

}
