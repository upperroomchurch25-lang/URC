using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace URC.Models
{
    public class Absence
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; }

        [ForeignKey("UserId")]
        public ApplicationUser User { get; set; } // حالا EF می‌دونه به کدام جدول رجوع کند

        [Required]
        public DateTime StartDate { get; set; }

        [Required]
        public DateTime EndDate { get; set; }
        public string? Reason { get; set; }
        // اضافه کن:
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }


}
