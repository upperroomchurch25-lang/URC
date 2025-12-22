using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace URC.Models
{
    public class RoleAssignmentHistory
    {
        [Key]
        public int Id { get; set; }

        public string UserId { get; set; }
        [ForeignKey(nameof(UserId))]
        public ApplicationUser User { get; set; }

        public int ChurchRoleId { get; set; }
        [ForeignKey(nameof(ChurchRoleId))]
        public ChurchRole Role { get; set; }

        public DateTime LastAssignedDate { get; set; } = DateTime.Now;
    }

}
