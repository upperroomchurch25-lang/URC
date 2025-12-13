using System.ComponentModel.DataAnnotations;

namespace URC.Models
{
    public class UserChurchRole
    {
        public string UserId { get; set; }
        public ApplicationUser User { get; set; }

        public int ChurchRoleId { get; set; }
        public ChurchRole ChurchRole { get; set; }
    }

}
