using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using URC.Data;
using URC.Models;

namespace URC.Controllers
{
    [AllowAnonymous]
    public class ConfirmAttendanceController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ConfirmAttendanceController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet("/ConfirmAttendance/{token}")]
        public async Task<IActionResult> Index(string token, string? status)
        {
            if (string.IsNullOrEmpty(token))
                return Content("Invalid link.");

            var assign = await _context.ChurchScheduleAssignments
                .Include(a => a.User)
                .Include(a => a.ChurchSchedule)
                .Include(a => a.ChurchRole)
                .FirstOrDefaultAsync(a => a.ConfirmationToken == token);

            if (assign == null)
                return Content("❌ Invalid or expired link.");

            if (assign.ChurchSchedule.IsConfirmed)
                return Content("✅ This schedule is finalized and cannot be changed.");

            // تغییر وضعیت فقط اگر Pending است
            if (assign.Status == AttendanceStatus.Pending)
            {
                assign.Status = (status == "absent") ? AttendanceStatus.Absent : AttendanceStatus.Accepted;
                assign.ConfirmationDate = DateTime.Now;
                await _context.SaveChangesAsync();
            }

            string message = assign.Status == AttendanceStatus.Accepted
                ? $"✅ Dear {assign.User.FullName ?? assign.User.UserName}, your attendance for <b>{assign.ChurchRole.NameEn}</b> on <b>{assign.ChurchSchedule.ServiceDate:dddd, dd MMM}</b> has been confirmed. Thank you!"
                : $"❌ Dear {assign.User.FullName ?? assign.User.UserName}, your absence for <b>{assign.ChurchRole.NameEn}</b> on <b>{assign.ChurchSchedule.ServiceDate:dddd, dd MMM}</b> has been recorded.";

            return View("ConfirmationResult", message);
        }
    }
}
