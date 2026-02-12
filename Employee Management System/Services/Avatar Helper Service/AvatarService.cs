namespace Employee_Management_System.Services
{
    public class AvatarService : IAvatarService
    {
        public string GenerateAvatarUrl(string firstName, string lastName, string? email = null, int size = 150)
        {
            // Clean the names
            firstName = (firstName ?? "User").Trim();
            lastName = (lastName ?? "").Trim();

            if (string.IsNullOrEmpty(firstName)) firstName = "User";

            // UI Avatars - generates beautiful initials-based avatars
            // Using professional blue color (#0D6EFD) - Bootstrap primary
            return $"https://ui-avatars.com/api/?name={firstName}+{lastName}&size={size}&background=0D6EFD&color=fff&length=2&font-size=0.5&rounded=true";

            // Alternative: DiceBear for more variety
            // return $"https://avatars.dicebear.com/api/initials/{firstName[0]}{lastName[0]}.svg?size={size}&backgroundColor=0D6EFD";
        }

        public string GenerateInitials(string firstName, string lastName)
        {
            var initials = "";

            if (!string.IsNullOrEmpty(firstName))
                initials += firstName[0];

            if (!string.IsNullOrEmpty(lastName))
                initials += lastName[0];

            return string.IsNullOrEmpty(initials) ? "U" : initials.ToUpper();
        }
    }
}

