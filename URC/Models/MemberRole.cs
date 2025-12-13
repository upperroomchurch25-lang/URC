namespace URC.Models
{
    public class MemberRole
    {
        public int MemberId { get; set; }
        public Member Member { get; set; }

        public int ChurchRoleId { get; set; }
        public ChurchRole ChurchRole { get; set; }
    }
}
