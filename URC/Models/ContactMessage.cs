using System.ComponentModel.DataAnnotations;

namespace URC.Models
{
    public class ContactMessage
    {
        public int Id { get; set; }

        [Required, MaxLength(100)]
        public string Name { get; set; }

        [Required, EmailAddress]
        public string Email { get; set; }

        [Required, MaxLength(1000)]
        public string Message { get; set; }

        public DateTime SentDate { get; set; } = DateTime.Now;
    }
}
