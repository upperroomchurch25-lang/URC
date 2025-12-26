using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using URC.Data;
using URC.Models;

namespace URC.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Member,GroupLeader,Admin")]
    public class MyScheduleController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public MyScheduleController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // 📅 صفحه اصلی برنامه‌های من

        public async Task<IActionResult> Index(string? userId = null)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
                return RedirectToAction("Login", "Account");

            var isAdmin = await _userManager.IsInRoleAsync(currentUser, "Admin");
            var isLeader = await _userManager.IsInRoleAsync(currentUser, "GroupLeader");

            IQueryable<ChurchScheduleAssignment> query = _context.ChurchScheduleAssignments
                .Include(a => a.ChurchSchedule)
                .Include(a => a.ChurchRole)
                .Include(a => a.User)
                .OrderBy(a => a.ChurchSchedule.ServiceDate);

            if (!isAdmin && !isLeader)
            {
                // فقط برنامه‌های خودش را ببیند
                query = query.Where(a => a.UserId == currentUser.Id);
            }
            else if (!string.IsNullOrEmpty(userId))
            {
                // ادمین یا لیدر می‌تونه برای شخص خاصی ببیند
                query = query.Where(a => a.UserId == userId);
            }

            var schedules = await query.ToListAsync();

            // برای Dropdown فهرست اعضا (در View)
            if (isAdmin || isLeader)
            {
                ViewBag.Users = await _context.Users
                    .OrderBy(u => u.FirstName).ThenBy(u =>u.LastName)
                    .Select(u => new { u.Id, u.FirstName, u.LastName })
                    .ToListAsync();
            }

            return View(schedules);
        }

        //public async Task<IActionResult> Index()
        //{
        //    var user = await _userManager.GetUserAsync(User);
        //    if (user == null)
        //        return RedirectToAction("Login", "Account");

        //    var schedules = await _context.ChurchScheduleAssignments
        //        .Include(a => a.ChurchSchedule)
        //        .Include(a => a.ChurchRole)
        //        .Where(a => a.UserId == user.Id)
        //        .OrderBy(a => a.ChurchSchedule.ServiceDate)
        //        .ToListAsync();

        //    return View(schedules);
        //}

        // 🙋‍♂️ کاربر اعلام کند که در یک برنامه غایب است
        [HttpPost]
        public async Task<IActionResult> MarkAbsent(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            var assignment = await _context.ChurchScheduleAssignments
                .Include(a => a.ChurchSchedule)
                .FirstOrDefaultAsync(a => a.Id == id && a.UserId == user.Id);

            if (assignment == null)
                return Forbid();

            assignment.ChurchSchedule.IsConfirmed = false;
            _context.Update(assignment.ChurchSchedule);
            await _context.SaveChangesAsync();

            TempData["Message"] = "Your absence has been recorded.";
            return RedirectToAction(nameof(Index));
        }

        // 🙌 اگر بعداً بخواد بگه حاضر است
        [HttpPost]
        public async Task<IActionResult> MarkAttendance(int assignmentId, bool isPresent)
        {
            var assignment = await _context.ChurchScheduleAssignments
                .Include(a => a.ChurchSchedule)
                .FirstOrDefaultAsync(a => a.Id == assignmentId);

            if (assignment == null)
                return Json(new { success = false, message = "Assignment not found." });

            if (assignment.ChurchSchedule.IsConfirmed)
                return Json(new { success = false, message = "This schedule is confirmed and cannot be modified." });

            // دسترسی کاربر فعلی
            var currentUser = await _userManager.GetUserAsync(User);
            var isAdmin = await _userManager.IsInRoleAsync(currentUser, "Admin");
            var isLeader = await _userManager.IsInRoleAsync(currentUser, "GroupLeader");

            // فقط ادمین و لیدر می‌تونن برای بقیه بزنن
            if (!isAdmin && !isLeader && assignment.UserId != currentUser.Id)
            {
                return Json(new { success = false, message = "Access denied. You can only update your own attendance." });
            }

            assignment.Status = isPresent ? AttendanceStatus.Accepted : AttendanceStatus.Absent;
            _context.Update(assignment);
            await _context.SaveChangesAsync();

            return Json(new { success = true });
        }


    }
}
