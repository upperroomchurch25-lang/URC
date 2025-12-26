namespace URC.Models
{
    public class UserRole
    {
        public string UserId { get; set; }
        public ApplicationUser User { get; set; }

        public int RoleId { get; set; }
        public double Weight { get; set; } = 1.0;
        public ChurchRole Role { get; set; }
    }

}
