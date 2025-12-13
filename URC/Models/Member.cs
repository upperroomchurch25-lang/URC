using System.ComponentModel.DataAnnotations;

namespace URC.Models
{
    public class Member
    {
        public int Id { get; set; }
        public ApplicationUser User { get; set; }
        public string FullName { get; set; }
        public string PhotoPath { get; set; }

        [Required, MaxLength(50)]
        public string FirstName { get; set; }

        [Required, MaxLength(50)]
        public string LastName { get; set; }

        public DateTime JoinDate { get; set; } = DateTime.Now;

        [EmailAddress]
        public string? Email { get; set; }

        [Phone]
        public string? Phone { get; set; }

        public bool IsActive { get; set; } = true;
        public string Status { get; set; } = "Active";

        public ICollection<MemberRole> MemberRoles { get; set; } = new List<MemberRole>();
        public ICollection<ScheduleAssignment> Assignments { get; set; } = new List<ScheduleAssignment>();
    }
}
