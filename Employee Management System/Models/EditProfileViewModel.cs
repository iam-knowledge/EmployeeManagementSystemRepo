using System.ComponentModel.DataAnnotations;

namespace Employee_Management_System.Models
{
    public class EditProfileViewModel
    {
        [Required]
        [StringLength(50, MinimumLength = 2)]
        [Display(Name = "First Name")]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [StringLength(50, MinimumLength = 2)]
        [Display(Name = "Last Name")]
        public string LastName { get; set; } = string.Empty;

        [Phone]
        [Display(Name = "Phone Number")]
        public string? PhoneNumber { get; set; }

        // Profile image properties
        public string? CurrentProfileImagePath { get; set; } // Path to current custom image
        public string AvatarUrl { get; set; } = string.Empty; // Generated avatar URL
        public IFormFile? ProfileImage { get; set; }
        public bool UseCustomImage { get; set; } // Whether to use custom image or avatar
        public bool RemoveImage { get; set; } // Remove custom image and use avatar
    }
}
