using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace AFHP_NewsSite.Models
{
    // User (extends IdentityUser) — adds FirstName, LastName, DOB, and List<Subscription>
    public class ApplicationUser : IdentityUser
    {
        [Required]
        [Display(Name = "First name")]
        [StringLength(100)]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Last name")]
        [StringLength(100)]
        public string LastName { get; set; } = string.Empty;

        [DataType(DataType.Date)]
        public DateOnly? DOB { get; set; } // (Date of Birth)

        public bool IsActive { get; set; }
        public virtual ICollection<Subscription> Subscriptions { get; set; } = new List<Subscription>();
    }
}
