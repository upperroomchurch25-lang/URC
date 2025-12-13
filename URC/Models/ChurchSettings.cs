using System.ComponentModel.DataAnnotations;


    using System;
    using System.ComponentModel.DataAnnotations;
    using System.ComponentModel.DataAnnotations.Schema;

    namespace URC.Models
    {
    public class ChurchSettings
    {
        [Key]
        public int Id { get; set; }

        [Display(Name = "Church Name")]
        public string? ChurchName { get; set; } // ← nullable باشه

        [Display(Name = "Location")]
        public string? Location { get; set; } // ← nullable باشه

        [Display(Name = "Service Date")]
        [DataType(DataType.Date)]
        public DateTime? ServiceDate { get; set; }
        [NotMapped]
        public string ServiceDayName => ServiceDate?.DayOfWeek.ToString();
        [Display(Name = "Service Start Time")]
        public TimeSpan? ServiceStartTime { get; set; }

        [Display(Name = "Program Type")]
        public string? ProgramType { get; set; }

        [Display(Name = "Is Active")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Created Date")]
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        // ارتباط با Church
        public int ChurchId { get; set; }

        [ForeignKey(nameof(ChurchId))]
        public Church? Church { get; set; } // ← nullable

    }

    public class Church
    {
        [Key]
        public int Id { get; set; }

        [Required, Display(Name = "Church Name")]
        public string Name { get; set; }

        [Display(Name = "City")]
        public string City { get; set; }

        [Display(Name = "Address")]
        public string Address { get; set; }
    }

}

//public class ChurchSettings
//{
//    public int Id { get; set; }

//    [Required(ErrorMessage = "Church name is required")]
//    [Display(Name = "Church Name")]
//    public string ChurchName { get; set; }

//    [Required(ErrorMessage = "Location is required")]
//    public string Location { get; set; }

//    [Display(Name = "Service Day")]
//    public DayOfWeek ServiceDay { get; set; } = DayOfWeek.Sunday;

//    [Display(Name = "Service Start Time")]
//    public TimeSpan ServiceStartTime { get; set; } = new TimeSpan(10, 30, 0);

//    [Display(Name = "Weeks Ahead to Plan")]
//    [Range(1, 52)]
//    public int PlanWeeksAhead { get; set; } = 4;

//    [Display(Name = "Effective Date")]
//    [DataType(DataType.Date)]
//    public DateTime EffectiveDate { get; set; } = DateTime.Now; // ✅ تاریخ تنظیمات
//}
//}




//using System.ComponentModel.DataAnnotations;

//namespace URC.Models
//{
//    public class ChurchSettings
//    {



//        public int Id { get; set; }

//        [Required(ErrorMessage = "Church name is required")]
//        [Display(Name = "Church Name")]
//        public string ChurchName { get; set; }

//        [Required(ErrorMessage = "Location is required")]
//        public string Location { get; set; }

//        [Display(Name = "Service Day")]
//        public DayOfWeek ServiceDay { get; set; } = DayOfWeek.Sunday;

//        [Display(Name = "Service Start Time")]
//        public TimeSpan ServiceStartTime { get; set; } = new TimeSpan(10, 30, 0);

//        [Display(Name = "Weeks Ahead to Plan")]
//        [Range(1, 52)]
//        public int PlanWeeksAhead { get; set; } = 4;
//    }



//}

