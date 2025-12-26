using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using URC.Data;
using URC.Models;

namespace URC.Controllers
{
    [Authorize]
    [AutoValidateAntiforgeryToken]
    [Area("Admin")]
    //[Authorize(Roles = "Admin,GroupLeader,Member")]
    public class AttendanceController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AttendanceController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // 📋 نمایش وضعیت حضور برای مدیر و لیدر
       // [Authorize(Roles = "Admin,GroupLeader")]
        public async Task<IActionResult> Index()
        {
            var list = await _context.ChurchScheduleAssignments
                .Include(a => a.User)
                .Include(a => a.ChurchRole)
                .Include(a => a.ChurchSchedule)
                .OrderByDescending(a => a.ChurchSchedule.ServiceDate)
                .ToListAsync();

            return View(list);
        }

        // 🙋‍♂️ اعضا فقط حضور خودشان را تغییر دهند
        [Authorize(Roles = "Member,GroupLeader,Admin")]
        [HttpPost]
        public async Task<IActionResult> MarkAttendance(int assignmentId, bool isPresent)
        {
            var assignment = await _context.ChurchScheduleAssignments
                .Include(a => a.User)
                .FirstOrDefaultAsync(a => a.Id == assignmentId);

            if (assignment == null)
                return Json(new { success = false, message = "Assignment not found." });

            // دسترسی کاربر فعلی
            var currentUser = await _userManager.GetUserAsync(User);
            var isAdmin = await _userManager.IsInRoleAsync(currentUser, "Admin");
            var isLeader = await _userManager.IsInRoleAsync(currentUser, "Leader");

            // فقط ادمین و لیدر می‌تونن برای بقیه بزنن
            if (!isAdmin && !isLeader && assignment.UserId != currentUser.Id)
            {
                return Json(new { success = false, message = "Access denied. You can only update your own attendance." });
            }

            // تغییر وضعیت
            assignment.Status = isPresent ? AttendanceStatus.Accepted : AttendanceStatus.Absent;
            _context.Update(assignment);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Attendance updated successfully." });
        }

        //   [HttpPost]
        //   public async Task<IActionResult> MarkAttendance(int assignmentId, bool isPresent)
        //   {
        //       try
        //       {
        //           var userId = _userManager.GetUserId(User);

        //           // پیدا کردن رکورد تخصیص مخصوص این کاربر
        //           var assignment = await _context.ChurchScheduleAssignments
        //               .Include(a => a.ChurchSchedule)
        //               .FirstOrDefaultAsync(a => a.Id == assignmentId && a.UserId == userId);

        //           if (assignment == null)
        //               return Json(new { success = false, message = "Assignment not found or unauthorized." });

        //           if (assignment.ChurchSchedule.IsConfirmed)
        //               return Json(new { success = false, message = "Schedule is already finalized." });

        //           // ثبت حضور یا غیبت فقط برای خود شخص
        //           assignment.Status = isPresent
        //? AttendanceStatus.Accepted
        //: AttendanceStatus.Absent;
        //           _context.Update(assignment);
        //           await _context.SaveChangesAsync();

        //           return Json(new { success = true });
        //       }
        //       catch (Exception ex)
        //       {
        //           return Json(new { success = false, message = ex.Message });
        //       }
        //   }

    }
}


//using Microsoft.AspNetCore.Authorization;
//using Microsoft.AspNetCore.Identity;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.EntityFrameworkCore;
//using URC.Data;
//using URC.Models;

//namespace URC.Controllers
//{
//    [Area("Admin")]
//    [Authorize(Roles = "Admin,GroupLeader,Member")]
//    public class AttendanceController : Controller
//    {
//        private readonly ApplicationDbContext _context;
//        private readonly UserManager<ApplicationUser> _userManager;

//        public AttendanceController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
//        {
//            _context = context;
//            _userManager = userManager;
//        }

//        // 📅 نمایش لیست حضور اعضا (برای Admin و GroupLeader)
//        [Authorize(Roles = "Admin,GroupLeader")]
//        public async Task<IActionResult> Index()
//        {
//            var attendanceList = await _context.ChurchScheduleAssignments
//                .Include(a => a.User)
//                .Include(a => a.ChurchSchedule)
//                .Include(a => a.ChurchRole)
//                .OrderByDescending(a => a.ChurchSchedule.ServiceDate)
//                .ToListAsync();

//            return View(attendanceList);
//        }

//        // 🙋‍♂️ اعضا فقط حضور خودشان را ثبت کنند
//        [Authorize(Roles = "Member,GroupLeader,Admin")]
//        [HttpPost]
//        public async Task<IActionResult> MarkAttendance(int scheduleId, bool isPresent)
//        {
//            var user = await _userManager.GetUserAsync(User);

//            // پیدا کردن رکورد تخصیص این کاربر
//            var assignment = await _context.ChurchScheduleAssignments
//                .Include(a => a.ChurchSchedule)
//                .Include(a => a.ChurchRole)
//                .FirstOrDefaultAsync(a => a.ChurchScheduleId == scheduleId && a.UserId == user.Id);

//            if (assignment == null)
//                return Forbid(); // کاربر مجاز نیست یا تخصیص ندارد

//            // تغییر وضعیت فقط برای این کاربر
//            assignment.IsConfirmed = isPresent;

//            _context.Update(assignment);
//            await _context.SaveChangesAsync();

//            return Json(new { success = true, message = isPresent ? "Marked as Present ✅" : "Marked as Absent ❌" });
//        }

//    }
//}
