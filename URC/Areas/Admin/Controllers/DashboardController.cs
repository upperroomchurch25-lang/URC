using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using URC.Data;
using URC.Models;
using System.Globalization;
using FluentEmail.Core;
using FluentEmail.Core;
//using QuestPDF.Fluent;
//using QuestPDF.Helpers;
//using QuestPDF.Infrastructure;
using System.IO;
using URC.Models;
using Rotativa.AspNetCore;
namespace URC.Areas.Admin.Controllers
{

    [Area("Admin")]
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var toDate = DateTime.Today;
            var fromDate = toDate.AddDays(-14); // دو هفته گذشته

            var result = await GetFilteredData(fromDate, toDate, null);
            ViewBag.DefaultFrom = fromDate.ToString("yyyy-MM-dd");
            ViewBag.DefaultTo = toDate.ToString("yyyy-MM-dd");
            ViewBag.ReportData = result;


            var model = new DashboardViewModel
            {
                UsersCount = await _context.Users.CountAsync(),
                RolesCount = await _context.ChurchRoles.CountAsync(),
                EventsCount = await _context.Events.CountAsync(),
                AbsencesCount = await _context.Absences.CountAsync(),
                LatestLog = await _context.ReminderLogs.OrderByDescending(l => l.CreatedAt).FirstOrDefaultAsync(),
                RecentLogs = await _context.ReminderLogs.OrderByDescending(l => l.CreatedAt).Take(10).ToListAsync(),
                RoleNames = _context.ChurchRoles.Select(r => r.NameEn).ToList(),
                RoleCounts = _context.ChurchRoles.Select(r => _context.UserRoles.Count(ur => ur.RoleId == r.Id)).ToList(),

                Weeks = await _context.ChurchSchedules
                            .OrderByDescending(s => s.ServiceDate)
                            .Take(4)
                            .Select(s => s.ServiceDate.ToString("MMM dd"))
                            .ToListAsync(),
                PresentTrend = await _context.ChurchScheduleAssignments
                            .Where(a => a.Status == AttendanceStatus.Accepted)
                            .GroupBy(a => a.ChurchSchedule.ServiceDate)
                            .OrderByDescending(g => g.Key)
                            .Take(4)
                            .Select(g => g.Count())
                            .ToListAsync(),
                AbsentTrend = await _context.ChurchScheduleAssignments
                            .Where(a => a.Status == AttendanceStatus.Absent)
                            .GroupBy(a => a.ChurchSchedule.ServiceDate)
                            .OrderByDescending(g => g.Key)
                            .Take(4)
                            .Select(g => g.Count())
                            .ToListAsync()
                // = await _context.ReminderLogs.OrderByDescending(l =>l).Take(10).ToListAsync(),
            };

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> GetFilteredReport(DateTime? fromDate, DateTime? toDate, int? roleId)
        {
            var query = _context.ChurchScheduleAssignments
                .Include(a => a.User)
                .Include(a => a.ChurchRole)
                .Include(a => a.ChurchSchedule)
                .AsQueryable();

            if (fromDate.HasValue)
                query = query.Where(a => a.ChurchSchedule.ServiceDate >= fromDate.Value);

            if (toDate.HasValue)
                query = query.Where(a => a.ChurchSchedule.ServiceDate <= toDate.Value);

            if (roleId.HasValue)
                query = query.Where(a => a.ChurchRoleId == roleId.Value);

            var result = await query
                .GroupBy(a => a.ChurchRole.NameEn)
                .Select(g => new
                {
                    Role = g.Key,
                    Present = g.Count(a => a.Status == AttendanceStatus.Accepted),
                    Absent = g.Count(a => a.Status == AttendanceStatus.Absent || a.Status == AttendanceStatus.SystemAbsent),
                    Total = g.Count()
                })
                .ToListAsync();

            return Json(result);
        }

        [Authorize(Roles = "Admin,GroupLeader")]
        [HttpGet]
        public async Task<IActionResult> ExportFilteredToPdf(DateTime? fromDate, DateTime? toDate, int? roleId)
        {
            var result = await GetFilteredData(fromDate, toDate, roleId);
            var settings = await _context.ChurchSettings.FirstOrDefaultAsync();

            ViewBag.FromDate = fromDate ?? DateTime.Today.AddDays(-14);
            ViewBag.ToDate = toDate ?? DateTime.Today;
            ViewBag.ChurchSettings = settings;

            return new ViewAsPdf("ReportPdfTemplate", result)
            {
                FileName = $"ChurchReport_{DateTime.Now:yyyyMMdd}.pdf",
                PageOrientation = Rotativa.AspNetCore.Options.Orientation.Portrait,
                PageSize = Rotativa.AspNetCore.Options.Size.A4
            };
        }

        [HttpPost]
        public async Task<IActionResult> SendFilteredReportEmail(DateTime? fromDate, DateTime? toDate, int? roleId, [FromServices] IFluentEmail email)
        {
            var result = await GetFilteredData(fromDate, toDate, roleId);
            var settings = await _context.ChurchSettings.FirstOrDefaultAsync();

            // 🔹 تولید PDF از همان View
            var pdf = new ViewAsPdf("ReportPdfTemplate", result)
            {
                PageOrientation = Rotativa.AspNetCore.Options.Orientation.Portrait,
                PageSize = Rotativa.AspNetCore.Options.Size.A4
            };

            var pdfBytes = await pdf.BuildFile(ControllerContext);

            string toEmail = "admin@church.com"; // یا کاربر فعلی
            await email
                .To(toEmail)
                .Subject("📊 Church Attendance Report")
                .Body($"Attached is the report from {fromDate:yyyy-MM-dd} to {toDate:yyyy-MM-dd}.")
                .Attach(new FluentEmail.Core.Models.Attachment
                {
                    Data = new MemoryStream(pdfBytes),
                    Filename = $"ChurchReport_{DateTime.Now:yyyyMMdd}.pdf",
                    ContentType = "application/pdf"
                })
                .SendAsync();

            return Json(new { success = true, message = "📧 Report emailed successfully!" });
        }


        private async Task<List<ReportItem>> GetFilteredData(DateTime? fromDate, DateTime? toDate, int? roleId)
        {
            var query = _context.ChurchScheduleAssignments
                .Include(a => a.ChurchRole)
                .Include(a => a.ChurchSchedule)
                .AsQueryable();

            if (fromDate.HasValue)
                query = query.Where(a => a.ChurchSchedule.ServiceDate >= fromDate.Value);
            if (toDate.HasValue)
                query = query.Where(a => a.ChurchSchedule.ServiceDate <= toDate.Value);
            if (roleId.HasValue)
                query = query.Where(a => a.ChurchRoleId == roleId.Value);

            var result = await query
                .GroupBy(a => a.ChurchRole.NameEn)
                .Select(g => new ReportItem
                {
                    Role = g.Key,
                    Present = g.Count(x => x.Status == AttendanceStatus.Accepted),
                    Absent = g.Count(x => x.Status == AttendanceStatus.Absent || x.Status == AttendanceStatus.SystemAbsent),
                    Total = g.Count()
                })
                .ToListAsync();

            return result;
        }


    }
}

  

// ===== Helper Extension =====
public static class DateTimeExtensions
    {
        public static DateTime StartOfWeek(this DateTime dt, DayOfWeek startOfWeek)
        {
            int diff = (7 + (dt.DayOfWeek - startOfWeek)) % 7;
            return dt.AddDays(-1 * diff).Date;
        }
    }
public class ReportItem
{
    public string Role { get; set; }
    public int Present { get; set; }
    public int Absent { get; set; }
    public int Total { get; set; }
}

// ===== ViewModel =====
public class DashboardViewModel
    {
    // Summary
    public int UsersCount { get; set; }
    public int RolesCount { get; set; }
    public int EventsCount { get; set; }
    public int AbsencesCount { get; set; }

    // Attendance trend
    public List<string> Weeks { get; set; } = new();
    public List<int> PresentTrend { get; set; } = new();
    public List<int> AbsentTrend { get; set; } = new();

    // Roles
    public List<string> RoleNames { get; set; } = new();
    public List<int> RoleCounts { get; set; } = new();

    // Reminder logs
    public ReminderLog LatestLog { get; set; }
    public List<ReminderLog> RecentLogs { get; set; } = new();

  
}
