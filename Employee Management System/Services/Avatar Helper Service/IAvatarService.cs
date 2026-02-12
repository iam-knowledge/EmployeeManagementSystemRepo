namespace Employee_Management_System.Services
{
        public interface IAvatarService
        {
            string GenerateAvatarUrl(string firstName, string lastName, string? email = null, int size = 150);
            string GenerateInitials(string firstName, string lastName);
        }
    
}
