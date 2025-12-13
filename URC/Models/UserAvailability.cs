using System.ComponentModel.DataAnnotations;

namespace URC.Models
{
    public class UserAvailability
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; }

        [Required]
        public DateTime StartDate { get; set; }

        [Required]
        public DateTime EndDate { get; set; }

        [StringLength(200)]
        public string? Reason { get; set; }

        public ApplicationUser User { get; set; }
        //public int Id { get; set; }

        //[Required]
        //public string UserId { get; set; }
        //public ApplicationUser User { get; set; }

        //[Required]
        //[DataType(DataType.Date)]
        //public DateTime Date { get; set; }

        //[Display(Name = "Absent")]
        //public bool IsAbsent { get; set; } = true;

        //[Display(Name = "Note (optional)")]
        //public string? Reason { get; set; }
    }
}
