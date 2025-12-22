using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace URC.Models
{
    public class Member
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(50)]
        [Display(Name = "First Name")]
        public string FirstName { get; set; }

        [Required, MaxLength(50)]
        [Display(Name = "Last Name")]
        public string LastName { get; set; }

        [NotMapped]
        [Display(Name = "Full Name")]
        public string FullName => $"{FirstName} {LastName}";

        [EmailAddress]
        [Display(Name = "Email Address")]
        public string? Email { get; set; }

        [Phone]
        [Display(Name = "Phone Number")]
        public string? Phone { get; set; }

        [Display(Name = "Join Date")]
        [DataType(DataType.Date)]
        public DateTime JoinDate { get; set; } = DateTime.Now;

        [Display(Name = "Photo")]
        public string? PhotoPath { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Status")]
        public string Status { get; set; } = "Active";

        // ارتباط‌ها در آینده (اختیاری)
        public ICollection<MemberRole>? MemberRoles { get; set; }
        public ICollection<ScheduleAssignment>? Assignments { get; set; }
    }
}


//using System.ComponentModel.DataAnnotations;

//namespace URC.Models
//{
//    public class Member
//    {
//        public int Id { get; set; }
//        public ApplicationUser User { get; set; }
//        public string FullName { get; set; }
//        public string PhotoPath { get; set; }

//        [Required, MaxLength(50)]
//        public string FirstName { get; set; }

//        [Required, MaxLength(50)]
//        public string LastName { get; set; }

//        public DateTime JoinDate { get; set; } = DateTime.Now;

//        [EmailAddress]
//        public string? Email { get; set; }

//        [Phone]
//        public string? Phone { get; set; }

//        public bool IsActive { get; set; } = true;
//        public string Status { get; set; } = "Active";

//        public ICollection<MemberRole> MemberRoles { get; set; } = new List<MemberRole>();
//        public ICollection<ScheduleAssignment> Assignments { get; set; } = new List<ScheduleAssignment>();
//    }
//}
