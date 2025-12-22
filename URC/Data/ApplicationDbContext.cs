using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.Reflection.Emit;
using URC.Models;


namespace URC.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<ChurchRole> ChurchRoles { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<UserRole> UserRoles { get; set; }
        public DbSet<UserChurchRole> UserChurchRoles { get; set; }
        public DbSet<ChurchSchedule> ChurchSchedules { get; set; }
      
        public DbSet<Member> Members { get; set; }
        public DbSet<MemberRole> MemberRoles { get; set; }
        public DbSet<UserAvailability> UserAvailabilities { get; set; }
        public DbSet<ChurchScheduleAssignment> ChurchScheduleAssignments { get; set; }
        public DbSet<RoleAssignmentHistory> RoleAssignmentHistories { get; set; }
        public DbSet<WeeklySchedule> WeeklySchedules { get; set; }
        //public DbSet<ChurchSettings> ChurchSettings { get; set; }
        public DbSet<ReminderLog> ReminderLogs { get; set; }

        public DbSet<Church> Churches { get; set; }
        public DbSet<ChurchSettings> ChurchSettings { get; set; }
        //public DbSet<AbsenceRequest> Absences { get; set; }
        public DbSet<Absence> Absences { get; set; }
        public DbSet<ScheduleAssignment> ScheduleAssignments { get; set; }
        public DbSet<News> News { get; set; }
        public DbSet<Event> Events { get; set; }
        public DbSet<ContactMessage> ContactMessages { get; set; }
        public DbSet<SystemProgress> SystemProgress { get; set; }
        protected override void OnModelCreating(ModelBuilder builder)
        {

            base.OnModelCreating(builder);
            foreach (var relationship in builder.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
            {
                relationship.DeleteBehavior = DeleteBehavior.Restrict;
            }



            builder.Entity<ChurchScheduleAssignment>()
       .HasOne(a => a.ChurchSchedule)
       .WithMany(s => s.Assignments)
       .HasForeignKey(a => a.ChurchScheduleId)
       .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ChurchScheduleAssignment>()
                .HasOne(a => a.ChurchRole)
                .WithMany()
                .HasForeignKey(a => a.ChurchRoleId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<ChurchScheduleAssignment>()
                .HasOne(a => a.User)
                .WithMany()
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Cascade); 

            // تنظیم UserRole (جدول واسط کاربر و نقش کلیسا)
            builder.Entity<UserRole>(entity =>
            {
                entity.HasKey(ur => new { ur.UserId, ur.RoleId });

                entity.HasOne(ur => ur.User)
                      .WithMany(u => u.UserRoles)
                      .HasForeignKey(ur => ur.UserId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(ur => ur.Role)
                      .WithMany(r => r.UserRoles)           // این خط مهمه!
                      .HasForeignKey(ur => ur.RoleId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // اگر UserChurchRole هم داری، این رو هم اضافه کن
            builder.Entity<UserChurchRole>(entity =>
            {
                entity.HasKey(ucr => new { ucr.UserId, ucr.ChurchRoleId });

                entity.HasOne(ucr => ucr.User)
                      .WithMany(u => u.UserChurchRoles)
                      .HasForeignKey(ucr => ucr.UserId);

                entity.HasOne(ucr => ucr.ChurchRole)
                      .WithMany(cr => cr.UserChurchRoles)
                      .HasForeignKey(ucr => ucr.ChurchRoleId);
            });

            // MemberRole
            builder.Entity<MemberRole>()
                .HasKey(mr => new { mr.MemberId, mr.ChurchRoleId });

            builder.Entity<MemberRole>()
                .HasOne(mr => mr.Member)
                .WithMany(m => m.MemberRoles)
                .HasForeignKey(mr => mr.MemberId);

            builder.Entity<MemberRole>()
                .HasOne(mr => mr.ChurchRole)
                .WithMany(c => c.MemberRoles)
                .HasForeignKey(mr => mr.ChurchRoleId);

           
            builder.Entity<UserAvailability>()
                .HasOne(a => a.User)
                .WithMany(u => u.Availabilities)
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Cascade);

          
        }
    }
}
