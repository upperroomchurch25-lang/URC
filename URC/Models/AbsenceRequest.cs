using System.ComponentModel.DataAnnotations;

namespace URC.Models
{
    public class AbsenceRequest
    {
        public int Id { get; set; }
        public string UserId { get; set; }
        public ApplicationUser User { get; set; }

        [Required]
        public DateTime FromDate { get; set; }

        [Required]
        public DateTime ToDate { get; set; }

        public string Reason { get; set; }

        public bool IsApproved { get; set; } = false; // تأیید توسط لیدر یا ادمین
    }

}
