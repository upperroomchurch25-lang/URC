using System.ComponentModel.DataAnnotations;

namespace URC.Models
{
    public class Event
    {
        public int Id { get; set; }

        [Required, MaxLength(100)]
        [Display(Name = "Title (English)")]
        public string Title { get; set; }
        [Required, MaxLength(200)]
        [Display(Name = "عنوان (فارسی)")]
        public string TitleFa { get; set; }
        [Required]
        [Display(Name = "Description (English)")]
        public string Description { get; set; }
        [Required]
        [Display(Name = "توضیح (فارسی)")]
        public string DescriptionFa { get; set; }

        [DataType(DataType.DateTime)]
        public DateTime EventDate { get; set; }
        [MaxLength(255)]
        public string? ImagePath { get; set; }
        [MaxLength(200)]
        public string? Location { get; set; }

        public bool IsPublic { get; set; } = true;
    }
}
