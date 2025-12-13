namespace URC.Models
{
    public class ScheduleAssignment
    {
        public int Id { get; set; }

        public int WeeklyScheduleId { get; set; }
        public WeeklySchedule WeeklySchedule { get; set; }

        public int MemberRoleId { get; set; }
        public MemberRole MemberRole { get; set; }

        public string AssignedRole { get; set; }
        public string? Notes { get; set; }
    }
}
