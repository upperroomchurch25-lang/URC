using System.ComponentModel.DataAnnotations;

namespace URC.Models
{
    public class News
    {
        public int Id { get; set; }

        [Required, MaxLength(150)]
       
        [Display(Name = "Title (English)")]
        public string Title { get; set; }
        [Required, MaxLength(200)]
        [Display(Name = "عنوان (فارسی)")]
        public string TitleFa { get; set; }
        [Required]
        [Display(Name = "Content (English)")]
        public string Content { get; set; }
        [Required]
        [Display(Name = "متن خبر (فارسی)")]
        public string ContentFa { get; set; }
  
        [MaxLength(255)]
        public string? ImagePath { get; set; }
        [Display(Name = "تاریخ انتشار")]
        public DateTime PublishDate { get; set; } = DateTime.Now;
    }
}
