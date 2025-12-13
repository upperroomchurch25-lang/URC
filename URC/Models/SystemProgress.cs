namespace URC.Models
{
    public class SystemProgress
    {
        public int Id { get; set; }
        public bool SettingsConfigured { get; set; } = false;
        public bool RolesDefined { get; set; } = false;
        public bool UsersAssigned { get; set; } = false;
        public bool AbsencesRecorded { get; set; } = false;
        public bool ScheduleGenerated { get; set; } = false;
        public bool ScheduleConfirmed { get; set; } = false;
    }

}
