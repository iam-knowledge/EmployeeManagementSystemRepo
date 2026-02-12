using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace Employee_Management_System.Models
{
    public class ApplicationUser : IdentityUser
    {
        [Required]
        [PersonalData]
        [Display(Name = "First Name")]
        [StringLength(50)]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [PersonalData]
        [Display(Name = "Last Name")]
        [StringLength(50)]
        public string LastName { get; set; } = string.Empty;

        [PersonalData]
        public DateTime CreatedAt { get; set; }

        [PersonalData]
        public bool IsActive { get; set; } = true;

        [PersonalData]
        public DateTime? LastLogin { get; set; }

        // New property for profile image
        public string? ProfileImagePath { get; set; }

        // Optional: Store avatar preference
        public bool UseCustomImage { get; set; }
    }
}
