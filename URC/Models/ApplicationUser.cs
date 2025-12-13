using Microsoft.AspNetCore.Identity;
using System;
using System.ComponentModel.DataAnnotations;

namespace URC.Models
{
    public class ApplicationUser : IdentityUser
    {
        [Required, StringLength(50)]
        public string FirstName { get; set; }

        [Required, StringLength(50)]
        public string LastName { get; set; }

        [StringLength(100)]
        public string? FullName => $"{FirstName} {LastName}";

        [Phone]
        [Display(Name = "Mobile Number")]
        public string? Phone { get; set; }

        [StringLength(100)]
        public string? Address { get; set; }

        [StringLength(100)]
        public string? EmergencyContact { get; set; }

        public bool IsActive { get; set; } = true;
        public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
        public ICollection<UserChurchRole> UserChurchRoles { get; set; } = new List<UserChurchRole>();
        public ICollection<UserAvailability> Availabilities { get; set; } = new List<UserAvailability>();
        public ICollection<ChurchScheduleAssignment> ScheduleAssignments { get; set; } = new List<ChurchScheduleAssignment>();
        public ICollection<Absence> Absences { get; set; } = new List<Absence>();

    }
}
