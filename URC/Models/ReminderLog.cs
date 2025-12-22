using System.ComponentModel.DataAnnotations;

namespace URC.Models
{
    public class ReminderLog
    {
        [Key]
        public int Id { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [Display(Name = "Service Date")]
        public DateTime ServiceDate { get; set; }

        [Display(Name = "Emails Sent")]
        public int EmailsSent { get; set; }

        [Display(Name = "SMS Sent")]
        public int SmsSent { get; set; }

        [Display(Name = "Errors")]
        public string? Errors { get; set; }
    }
}
