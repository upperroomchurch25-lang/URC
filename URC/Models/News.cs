using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace URC.Models
{
    public class News
    {
        public int Id { get; set; }
        [Display(Name = "Title (English)")]
        public string? Title { get; set; }
        //[Required, MaxLength(200)]
        [Display(Name = "عنوان (فارسی)")]
        public string? TitleFa { get; set; }
        [Display(Name = "Content (English)")]
        public string? Content { get; set; }
        [Display(Name = "متن خبر (فارسی)")]
        public string? ContentFa { get; set; }

        public string? MainImagePath { get; set; } // عکس اصلی

        // عکس‌های گالری - ذخیره‌شده به‌صورت لیست مسیرها (مثل JSON)
        public string? GalleryImagesJson { get; set; }

        [NotMapped]
        public List<string> GalleryImages
        {
            get => string.IsNullOrEmpty(GalleryImagesJson)
                ? new List<string>()
                : System.Text.Json.JsonSerializer.Deserialize<List<string>>(GalleryImagesJson)!;
            set => GalleryImagesJson = System.Text.Json.JsonSerializer.Serialize(value);
        }

        public DateTime PublishDate { get; set; }
    }

    //public class News
    //{
    //    public int Id { get; set; }

    //    [Required, MaxLength(150)]

    //    [Display(Name = "Title (English)")]
    //    public string Title { get; set; }
    //    [Required, MaxLength(200)]
    //    [Display(Name = "عنوان (فارسی)")]
    //    public string TitleFa { get; set; }
    //    [Required]
    //    [Display(Name = "Content (English)")]
    //    public string Content { get; set; }
    //    [Required]
    //    [Display(Name = "متن خبر (فارسی)")]
    //    public string ContentFa { get; set; }

    //    [MaxLength(255)]
    //    public string? ImagePath { get; set; }
    //    [Display(Name = "تاریخ انتشار")]
    //    public DateTime PublishDate { get; set; } = DateTime.Now;
    //}
}
