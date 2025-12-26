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


        //private byte[] GeneratePdfReport(List<ReportItem> data, DateTime? fromDate, DateTime? toDate)
        //{
        //    // اگر داده یا تاریخ نداشتیم، پیش‌فرض بده
        //    data ??= new List<ReportItem>();
        //    fromDate ??= DateTime.Today.AddDays(-14);
        //    toDate ??= DateTime.Today;

        //    var logoPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images/church-logo.png");
        //    if (!System.IO.File.Exists(logoPath))
        //        logoPath = null; // بدون لوگو اگر نبود

        //    var document = Document.Create(container =>
        //    {
        //        container.Page(page =>
        //        {
        //            page.Margin(40);

        //            // Header
        //            page.Header().Row(row =>
        //            {
        //                if (logoPath != null)
        //                    row.ConstantItem(60).Image(logoPath, ImageScaling.FitWidth);

        //                row.RelativeItem().AlignCenter()
        //                    .Text("URC Church - Weekly Attendance Report")
        //                    .Bold().FontSize(18);
        //            });

        //            // Report Info
        //            page.Content().Column(col =>
        //            {
        //                col.Item().PaddingBottom(10).Text(
        //                    $"Report Period: {fromDate:yyyy-MM-dd} → {toDate:yyyy-MM-dd}")
        //                    .FontSize(12).Italic();

        //                // Data table
        //                col.Item().Table(table =>
        //                {
        //                    table.ColumnsDefinition(columns =>
        //                    {
        //                        columns.RelativeColumn(3);
        //                        columns.RelativeColumn(1);
        //                        columns.RelativeColumn(1);
        //                        columns.RelativeColumn(1);
        //                    });

        //                    // Header
        //                    table.Header(header =>
        //                    {
        //                        header.Cell().Element(CellStyle).Text("Role");
        //                        header.Cell().Element(CellStyle).Text("Present");
        //                        header.Cell().Element(CellStyle).Text("Absent");
        //                        header.Cell().Element(CellStyle).Text("Total");

        //                        static IContainer CellStyle(IContainer container)
        //                            => container.Background("#eeeeee")
        //                                .Padding(5)
        //                                .DefaultTextStyle(x => x.Bold());
        //                    });

        //                    // Rows
        //                    foreach (var item in data)
        //                    {
        //                        table.Cell().Padding(5).Text(item.Role);
        //                        table.Cell().Padding(5).Text(item.Present.ToString());
        //                        table.Cell().Padding(5).Text(item.Absent.ToString());
        //                        table.Cell().Padding(5).Text(item.Total.ToString());
        //                    }
        //                });
        //            });

        //            // Footer
        //            page.Footer()
        //                .AlignRight()
        //                .Text($"Generated on {DateTime.Now:yyyy-MM-dd HH:mm}")
        //                .FontSize(10);
        //        });
        //    });

        //    return document.GeneratePdf();
        //}



    }


    //public class DashboardController : Controller
    //{
    //    private readonly ApplicationDbContext _context;

    //    public DashboardController(ApplicationDbContext context)
    //    {
    //        _context = context;
    //    }

    //    public async Task<IActionResult> Index()
    //    {
    //        var model = new DashboardViewModel();

    //        // ===== Summary Cards =====
    //        model.UsersCount = await _context.Users.CountAsync();
    //        model.RolesCount = await _context.ChurchRoles.CountAsync();
    //        model.EventsCount = await _context.Events.CountAsync();
    //        model.AbsencesCount = await _context.Absences.CountAsync();

    //        // ===== Attendance Trend (last 4 weeks) =====
    //        var today = DateTime.Today;
    //        model.Weeks = new List<string>();
    //        model.PresentTrend = new List<int>();
    //        model.AbsentTrend = new List<int>();

    //        for (int i = 3; i >= 0; i--)
    //        {
    //            var startOfWeek = today.AddDays(-7 * i).StartOfWeek(DayOfWeek.Sunday);
    //            var endOfWeek = startOfWeek.AddDays(6);

    //            model.Weeks.Add($"{startOfWeek:MM/dd} - {endOfWeek:MM/dd}");

    //            var presentCount = await _context.ChurchScheduleAssignments
    //                .CountAsync(a => a.Status == AttendanceStatus.Accepted &&
    //                                 a.ChurchSchedule.ServiceDate.Date >= startOfWeek &&
    //                                 a.ChurchSchedule.ServiceDate.Date <= endOfWeek);
    //            var absentCount = await _context.ChurchScheduleAssignments
    //                .CountAsync(a => (a.Status == AttendanceStatus.Absent || a.Status == AttendanceStatus.SystemAbsent) &&
    //                                 a.ChurchSchedule.ServiceDate.Date >= startOfWeek &&
    //                                 a.ChurchSchedule.ServiceDate.Date <= endOfWeek);

    //            model.PresentTrend.Add(presentCount);
    //            model.AbsentTrend.Add(absentCount);
    //        }

    //        // ===== Role Distribution =====
    //        model.RoleNames = await _context.ChurchRoles
    //            .Select(r => r.NameEn)
    //            .ToListAsync();

    //        model.RoleCounts = new List<int>();
    //        foreach (var role in await _context.ChurchRoles.ToListAsync())
    //        {
    //            var count = await _context.ChurchScheduleAssignments
    //                .CountAsync(a => a.ChurchRoleId == role.Id);
    //            model.RoleCounts.Add(count);
    //        }

    //        // ===== Send History (Reminder Logs) =====
    //        var logs = await _context.ReminderLogs
    //            .OrderByDescending(l => l.CreatedAt)
    //            .Take(10)
    //            .ToListAsync();

    //        model.LatestLog = logs.FirstOrDefault();

    //        model.SendDates = logs.Select(l => l.CreatedAt.ToString("MM/dd/yyyy")).ToList();
    //        model.SendEmailCounts = logs.Select(l => l.EmailsSent).ToList();
    //        model.SendSmsCounts = logs.Select(l => l.SmsSent).ToList();

    //        return View(model);
    //    }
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

    //    // Summary
    //    public int UsersCount { get; set; }
    //    public int RolesCount { get; set; }
    //    public int EventsCount { get; set; }
    //    public int AbsencesCount { get; set; }

    //    // Attendance Trend
    //    public List<string> Weeks { get; set; } = new();
    //    public List<int> PresentTrend { get; set; } = new();
    //    public List<int> AbsentTrend { get; set; } = new();

    //    // Role Distribution
    //    public List<string> RoleNames { get; set; } = new();
    //    public List<int> RoleCounts { get; set; } = new();

    //    // Send History
    //    public List<string> SendDates { get; set; } = new();
    //    public List<int> SendEmailCounts { get; set; } = new();
    //    public List<int> SendSmsCounts { get; set; } = new();

    //    // Latest Log
    //    public ReminderLog LatestLog { get; set; }
}
//}


//using Microsoft.AspNetCore.Authorization;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.EntityFrameworkCore;
//using URC.Data;
//using URC.Models;

//using Microsoft.AspNetCore.Mvc;
//using Microsoft.EntityFrameworkCore;
//using System.Globalization;
//using URC.Data;

//namespace URC.Areas.Admin.Controllers
//{
//    [Area("Admin")]
//    [Authorize]
//    public class DashboardController : Controller
//    {
//        private readonly ApplicationDbContext _context;

//        public DashboardController(ApplicationDbContext context)
//        {
//            _context = context;
//        }

//        public async Task<IActionResult> Index()
//        {
//            ViewBag.UsersCount = await _context.Users.CountAsync();
//            ViewBag.RolesCount = await _context.ChurchRoles.CountAsync();
//            ViewBag.EventsCount = await _context.Events.CountAsync();
//            ViewBag.AbsencesCount = await _context.Absences.CountAsync();

//            // آمار حضور و غیاب
//            ViewBag.PresentCount = await _context.ChurchScheduleAssignments.CountAsync(a => a.Status == AttendanceStatus.Accepted);
//            ViewBag.AbsentCount = await _context.ChurchScheduleAssignments.CountAsync(a => a.Status == AttendanceStatus.Absent);

//            // نقش‌ها
//            ViewBag.RoleNames = _context.ChurchRoles.Select(r => r.NameEn).ToList();
//            ViewBag.RoleCounts = _context.ChurchRoles
//                .Select(r => _context.UserRoles.Count(ur => ur.RoleId == r.Id))
//                .ToList();

//            var latestLog = await _context.ReminderLogs
//               .OrderByDescending(l => l.CreatedAt)
//               .FirstOrDefaultAsync();

//            var allLogs = await _context.ReminderLogs
//                .OrderByDescending(l => l.CreatedAt)
//                .Take(10)
//                .ToListAsync();

//            ViewBag.LatestLog = latestLog;
//            return View(allLogs);

//        }
//    }
//}
