using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using URC.Areas.Admin.Controllers;
using URC.Data;
using URC.Models;
using URC.Areas.Admin.Controllers;
using URC.Controllers;
using Microsoft.AspNetCore.Identity;
using Moq;
using Microsoft.Extensions.Configuration;
namespace URC.Tests
{
    public class UnitTest1
    {
        [Fact]
        public async Task SaveSettings_Should_Replace_Previous_Active_Setting()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase("Test_Settings").Options;
            var context = new ApplicationDbContext(options);

            context.ChurchSettings.Add(new ChurchSettings { ChurchName = "Old", IsActive = true });
            context.SaveChanges();

            var controller = new ChurchSettingsController(context);
            await controller.Create(new ChurchSettings { ChurchName = "New", IsActive = true });

            var active = context.ChurchSettings.FirstOrDefault(x => x.IsActive);
            active.ChurchName.Should().Be("New");
        }
        [Fact]
        public void CreateRole_Should_Set_RequiredCount()
        {
            var role = new ChurchRole { NameEn = "Welcome", RequiredCountPerService = 3 };
            role.RequiredCountPerService.Should().Be(3);
        }


// ساخت UserManager جعلی
  
    [Fact]
        public async Task Generate_Should_Create_New_Schedule_And_Exclude_Absent_Users()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase("Test_Schedule").Options;
            var context = new ApplicationDbContext(options);

            var role = new ChurchRole { Id = 1, NameEn = "Worship",NameFa="سرود'", RequiredCountPerService = 2, IsActive = true };
            context.ChurchRoles.Add(role);

            var user1 = new ApplicationUser { Id = "1", UserName = "John", FirstName = "Ali", LastName = "Mohamadi" };
            var user2 = new ApplicationUser { Id = "2", UserName = "Mary", FirstName = "Ali", LastName = "Mohamadi" };
            context.Users.AddRange(user1, user2);

            context.UserRoles.Add(new UserRole { UserId = "1", RoleId = 1 });
            context.UserRoles.Add(new UserRole { UserId = "2", RoleId = 1 });

            context.Absences.Add(new Absence
            {
                UserId = "2",
                StartDate = DateTime.Today,
                EndDate = DateTime.Today.AddDays(7)
            });

            context.SaveChanges();
            
            // ساخت IConfiguration جعلی
            var mockConfig = new Mock<IConfiguration>();

            // حالا کنترلر رو با هر دو بساز
            var controller = new ChurchSchedulesController(context, mockConfig.Object);

           // var controller = new ChurchSchedulesController(context);
            var result = await controller.Generate();

            var assigned = context.ChurchScheduleAssignments.ToList();
            assigned.Should().HaveCount(1);
            assigned.First().UserId.Should().Be("1");
        }
        [Fact]
        public async Task AddAbsence_Should_Not_Allow_Overlapping_Dates()
        {
            var store = new Mock<IUserStore<ApplicationUser>>();
            var userManagerMock = new Mock<UserManager<ApplicationUser>>(
                store.Object, null, null, null, null, null, null, null, null
            );

            // حالا کنترلر رو با context و userManagerMock بساز
    

            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase("Test_Absence").Options;
            var context = new ApplicationDbContext(options);

            context.Absences.Add(new Absence
            {
                UserId = "1",
                StartDate = DateTime.Today,
                EndDate = DateTime.Today.AddDays(5)
            });
            context.SaveChanges();
            var controller = new AbsencesController(context, userManagerMock.Object);
            //var controller = new AbsencesController(context,userManager);
            var result = await controller.Create(new Absence
            {
                UserId = "1",
                StartDate = DateTime.Today.AddDays(3),
                EndDate = DateTime.Today.AddDays(7)
            });

            var count = context.Absences.Count();
            count.Should().Be(1); // چون تداخل داشت
        }
        [Fact]
        public async Task AssignRole_Should_Add_UserRole()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase("Test_UserRole").Options;
            var context = new ApplicationDbContext(options);

            context.Users.Add(new ApplicationUser { Id = "1", UserName = "Ali" ,FirstName = "Ali", LastName = "Mohamadi" });
            context.ChurchRoles.Add(new ChurchRole { Id = 1, NameEn = "Greeter" ,NameFa="مدیر"});
            context.SaveChanges();

            var controller = new UserRolesController(context);
            var result = await controller.AssignRole("1", 1);

            context.UserRoles.Count().Should().Be(1);
        }



    }
}