using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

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

        [DataType(DataType.DateTime)]
        [Display(Name = "Registration Date")]
        public DateTime RegistrationDate { get; set; } = DateTime.UtcNow;

        public bool IsActive { get; set; } = true;

        [NotMapped]
        public bool HasSubscribtion { get; set; } = false;
        public virtual ICollection<Subscription> Subscriptions { get; set; } = new List<Subscription>();
    }
}
