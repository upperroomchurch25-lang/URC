using URC.Models;
namespace URC.Models
{
    public enum AttendanceStatus
    {
        Pending = 0,
        Accepted = 1,
        Absent = 2,
        SystemAbsent = 3
    }

    public class ChurchScheduleAssignment
    {
        public int Id { get; set; }
        public int ChurchScheduleId { get; set; }
        public ChurchSchedule ChurchSchedule { get; set; }
        public string UserId { get; set; }
        public ApplicationUser User { get; set; }
        public int ChurchRoleId { get; set; }
        public ChurchRole ChurchRole { get; set; }

        public string ConfirmationToken { get; set; }
        public DateTime? ConfirmationDate { get; set; }

        // جدید
        public AttendanceStatus Status { get; set; } = AttendanceStatus.Pending;
    }


}