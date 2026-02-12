namespace Employee_Management_System.Models
{
    public class ProfileViewModel
    {
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public List<string> Roles { get; set; } = new List<string>();
        public string? PhoneNumber { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool EmailConfirmed { get; set; }
        public DateTime? LastLogin { get; set; }

        

        // Profile image properties
        public string? ProfileImagePath { get; set; }
        public string AvatarUrl { get; set; } = string.Empty; // Generated avatar URL
        public bool UseCustomImage { get; set; }
    }
}