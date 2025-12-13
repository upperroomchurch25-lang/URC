namespace URC.Models
{
    public class WeeklySchedule
    {
        public int Id { get; set; }
        public DateTime WeekStart { get; set; }
        public ICollection<ChurchSchedule> Schedules { get; set; } = new List<ChurchSchedule>();
        public DateTime WeekEndDate { get; set; }

        public string? Description { get; set; }

        public string Status { get; set; } = "Draft"; // Draft, Final, Published
        
    }
}
