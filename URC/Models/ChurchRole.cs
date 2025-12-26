using System.ComponentModel.DataAnnotations;

namespace URC.Models
{
    // ChurchRole.cs
    public class ChurchRole
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Role name (English) is required")]
        [Display(Name = "Role Name (English)")]
        public string NameEn { get; set; }

        [Required(ErrorMessage = "Role name (Farsi) is required")]
        [Display(Name = "Role Name (Farsi)")]
        public string NameFa { get; set; }

        [Display(Name = "Required People Per Service")]
        [Range(1, 10)]
        public int RequiredCountPerService { get; set; }
        [Display(Name = "Required Men")]
        public int RequiredMen { get; set; } = 0;

        [Display(Name = "Required Women")]
        public int RequiredWomen { get; set; } = 0;
        // ✅ جدید
        [Display(Name = "Use Weight in Assignment")]
        public bool UseWeight { get; set; } = false;
        [Display(Name = "Non Repeatable Role")]
        public bool IsNonRepeatable { get; set; } = false;


        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;
        public ICollection<MemberRole> MemberRoles { get; set; } = new List<MemberRole>();
        public ICollection<UserChurchRole> UserChurchRoles { get; set; } = new List<UserChurchRole>();
        public virtual ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
    }

}
