using System.ComponentModel.DataAnnotations;

namespace Employee_Management_System.Models
{
    public class ResendEmailConfirmationViewModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;
    }
}
