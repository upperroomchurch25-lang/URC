using System.ComponentModel.DataAnnotations;
using URC.Models;
namespace URC.Models
{
    // ChurchSchedule.cs
    public class ChurchSchedule
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Service Date")]
        public DateTime ServiceDate { get; set; }
        //public int ChurchRoleId { get; set; }
        //public ChurchRole? ChurchRole { get; set; }
        public bool IsConfirmed { get; set; } = false;

        // Navigation
       public int? ChurchRoleId { get; set; }  // در صورت نیاز به نقش کلی، نگه دار

        public ChurchRole? ChurchRole { get; set; }
        public bool ReminderSent { get; set; } = false;

        public ICollection<ChurchScheduleAssignment> Assignments { get; set; } = new List<ChurchScheduleAssignment>();
    }

}