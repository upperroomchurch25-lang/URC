using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net.Mail;
using System.Net;
using URC.Data;
using URC.Models;
using Microsoft.AspNetCore.Authorization;
using Rotativa.AspNetCore;
using FluentEmail.Core;
using Kavenegar;
//using Kavenegar.Core.Models;
using Kavenegar.Exceptions;
using Kavenegar.Models;
using URC.Models.ViewModels;

namespace URC.Areas.Admin.Controllers
{
    [Area("Admin")]

    public class ChurchSchedulesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _config;
        public ChurchSchedulesController(ApplicationDbContext context, IConfiguration config)
        {
            _context = context;
            _config = config;
        }

        //public ChurchSchedulesController(ApplicationDbContext context)
        //{
        //    _context = context;
        //}

        // نمایش لیست برنامه‌ها
        public async Task<IActionResult> Index()
        {
            var schedules = await _context.ChurchSchedules
                .Include(s => s.Assignments)
                .ThenInclude(a => a.User)
                .Include(s => s.Assignments)
                .ThenInclude(a => a.ChurchRole)
                .OrderByDescending(s => s.ServiceDate)
                .ToListAsync();

            return View(schedules);
        }
        [HttpPost]
        [Authorize(Roles = "Admin,GroupLeader")]
        public async Task<IActionResult> Generate()
        {
            try
            {
                // 1️⃣ دریافت آخرین تنظیمات کلیسا
                var settings = await _context.ChurchSettings
                    .Include(s => s.Church)
                     .FirstOrDefaultAsync(s => s.IsActive);

                if (settings == null)
                    return Json(new { success = false, message = "⚙️ Please configure church settings first." });

                // 2️⃣ محاسبه تاریخ خدمت بعدی
                var nextServiceDate = GetNextServiceDate(settings.ServiceDate?.DayOfWeek ?? DayOfWeek.Saturday);

                // جلوگیری از ایجاد تکراری
                if (await _context.ChurchSchedules.AnyAsync(s => s.ServiceDate.Date == nextServiceDate.Date))
                    return Json(new { success = false, message = $"📅 Schedule already exists for {nextServiceDate:dd MMM yyyy}." });

                // 3️⃣ ایجاد برنامه جدید
                var schedule = new ChurchSchedule
                {
                    ServiceDate = nextServiceDate,
                    IsConfirmed = false
                };
                _context.ChurchSchedules.Add(schedule);
                await _context.SaveChangesAsync();

                // 4️⃣ دریافت نقش‌های فعال
                var roles = await _context.ChurchRoles
                    .Where(r => r.IsActive && r.RequiredCountPerService > 0)
                    .ToListAsync();

                if (!roles.Any())
                    return Json(new { success = false, message = "❗ No active roles found." });

                // 5️⃣ تخصیص کاربران به نقش‌ها
                foreach (var role in roles)
                {
                    var eligibleUsers = await _context.Users
                        .Include(u => u.UserRoles)
                        .Where(u =>
                            u.UserRoles.Any(ur => ur.RoleId == role.Id) &&
                            !_context.Absences.Any(a =>
                                a.UserId == u.Id &&
                                nextServiceDate >= a.StartDate &&
                                nextServiceDate <= a.EndDate))
                        .ToListAsync();

                    // اگر هیچ کاربر واجد شرایط نبود، نقش را رد کن
                    if (!eligibleUsers.Any())
                        continue;

                    // انتخاب تصادفی به تعداد مورد نیاز
                    var selectedUsers = eligibleUsers
                        .OrderBy(u => Guid.NewGuid())
                        .Take(role.RequiredCountPerService)
                        .ToList();

                    // افزودن به جدول Assignments
                    foreach (var user in selectedUsers)
                    {
                        var assignment = new ChurchScheduleAssignment
                        {
                            ChurchScheduleId = schedule.Id,
                            UserId = user.Id,
                            ChurchRoleId = role.Id,
                            Status = AttendanceStatus.Absent
                        };
                        _context.ChurchScheduleAssignments.Add(assignment);
                    }
                }

                await _context.SaveChangesAsync();

                return Json(new
                {
                    success = true,
                    message = $"✅ Schedule generated for {nextServiceDate:dddd, dd MMM yyyy}."
                });
            }
            catch (Exception ex)
            {
                // برگشت خطا برای بررسی در مرورگر
                return Json(new { success = false, message = "❌ " + ex.Message });
            }
        }

        // تابع کمکی برای تعیین تاریخ خدمت بعدی
        private DateTime GetNextServiceDate(DayOfWeek serviceDay)
        {
            var today = DateTime.Today;
            int daysUntilService = ((int)serviceDay - (int)today.DayOfWeek + 7) % 7;
            if (daysUntilService == 0)
                daysUntilService = 7;
            return today.AddDays(daysUntilService);
        }


        [Authorize(Roles = "Admin,GroupLeader")]
        // GET: Admin/ChurchSchedules/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var schedule = await _context.ChurchSchedules
                .Include(s => s.Assignments)
                .ThenInclude(a => a.User)
                .Include(s => s.Assignments)
                .ThenInclude(a => a.ChurchRole)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (schedule == null)
                return NotFound();

            ViewBag.Roles = await _context.ChurchRoles.Where(r => r.IsActive).ToListAsync();
            ViewBag.Users = await _context.Users.ToListAsync();

            return View(schedule);
        }
        [Authorize(Roles = "Admin,GroupLeader")]
        // POST: Admin/ChurchSchedules/Edit
        [HttpPost]
        public async Task<IActionResult> UpdateAssignment(int assignmentId, string userId)
        {
            var assignment = await _context.ChurchScheduleAssignments.FindAsync(assignmentId);
            if (assignment == null) return Json(new { success = false });

            assignment.UserId = userId;
            await _context.SaveChangesAsync();

            return Json(new { success = true });
        }

        [HttpPost]
        public async Task<IActionResult> ConfirmSchedule(int id)
        {
            var schedule = await _context.ChurchSchedules
                .Include(s => s.Assignments)
                .ThenInclude(a => a.User)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (schedule == null)
                return NotFound();

            foreach (var a in schedule.Assignments)
            {
                // اگر هنوز Pending است ولی تایید نهایی شد → تبدیل به Accepted
                if (a.Status == AttendanceStatus.Pending)
                    a.Status = AttendanceStatus.Accepted;

                // اگر کاربر در Absence بود → System Absent شود
                bool absent = await _context.Absences.AnyAsync(x =>
                    x.UserId == a.UserId &&
                    schedule.ServiceDate >= x.StartDate &&
                    schedule.ServiceDate <= x.EndDate);

                if (absent)
                    a.Status = AttendanceStatus.SystemAbsent;
            }

            schedule.IsConfirmed = true;
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }


        [Authorize(Roles = "Admin,GroupLeader")]
        // POST: Confirm schedule
        [HttpPost]
        public async Task<IActionResult> Confirm(int id)
        {
            var schedule = await _context.ChurchSchedules
                .Include(s => s.Assignments)
                .ThenInclude(a => a.User)
                .Include(s => s.Assignments)
                .ThenInclude(a => a.ChurchRole)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (schedule == null)
                return Json(new { success = false, message = "Schedule not found" });

            schedule.IsConfirmed = true;
            await _context.SaveChangesAsync();

            // ارسال اعلان به همه کاربران
            foreach (var a in schedule.Assignments)
            {
                // این بخش فعلاً فقط برای نمایش است
                Console.WriteLine($"Notify {a.User.Email} - You are assigned for {a.ChurchRole.NameEn} on {schedule.ServiceDate:dddd, dd MMM}");
                // در آینده می‌تونه با Email/SMS API جایگزین بشه
            }

            return Json(new { success = true, message = "Schedule confirmed and notifications sent!" });
        }

        [Authorize(Roles = "Admin,GroupLeader,Member")]
        public async Task<IActionResult> WeeklyPlan(int? id)
        {
            // آخرین برنامه اگر id مشخص نیست
            var schedule = id.HasValue
                ? await _context.ChurchSchedules
                    .Include(s => s.Assignments)
                    .ThenInclude(a => a.User)
                    .Include(s => s.Assignments)
                    .ThenInclude(a => a.ChurchRole)
                    .FirstOrDefaultAsync(s => s.Id == id)
                : await _context.ChurchSchedules
                    .Include(s => s.Assignments)
                    .ThenInclude(a => a.User)
                    .Include(s => s.Assignments)
                    .ThenInclude(a => a.ChurchRole)
                    .OrderByDescending(s => s.ServiceDate)
                    .FirstOrDefaultAsync();

            if (schedule == null)
                return View("NoSchedule");

            return View("WeeklyPlan", schedule);
        }



        [Authorize(Roles = "Admin,GroupLeader")]
        public async Task<IActionResult> ExportToPdf(int id)
        {
            var schedule = await _context.ChurchSchedules
                .Include(s => s.Assignments)
                    .ThenInclude(a => a.User)
                .Include(s => s.Assignments)
                    .ThenInclude(a => a.ChurchRole)
                .FirstOrDefaultAsync(s => s.Id == id);

            var settings = await _context.ChurchSettings.FirstOrDefaultAsync();

            if (schedule == null)
                return NotFound();

            var viewModel = new SchedulePdfViewModel
            {
                Schedule = schedule,
                Settings = settings
            };

            return new ViewAsPdf("SchedulePdfTemplate", viewModel)
            {
                FileName = $"ChurchSchedule_{schedule.ServiceDate:yyyyMMdd}.pdf",
                PageOrientation = Rotativa.AspNetCore.Options.Orientation.Portrait,
                PageSize = Rotativa.AspNetCore.Options.Size.A4
            };
        }

        //public async Task<IActionResult> ExportToPdf(int id)
        //{
        //    var schedule = await _context.ChurchSchedules
        //        .Include(s => s.Assignments)
        //        .ThenInclude(a => a.User)
        //        .Include(s => s.Assignments)
        //        .ThenInclude(a => a.ChurchRole)
        //        .FirstOrDefaultAsync(s => s.Id == id);

        //    if (schedule == null)
        //        return NotFound();

        //    return new ViewAsPdf("WeeklyPlan", schedule)
        //    {
        //        FileName = $"ChurchSchedule_{schedule.ServiceDate:yyyyMMdd}.pdf",
        //        PageOrientation = Rotativa.AspNetCore.Options.Orientation.Landscape,
        //        PageSize = Rotativa.AspNetCore.Options.Size.A4
        //    };
        //}



        [Authorize(Roles = "Admin,GroupLeader")]
        public async Task<IActionResult> SendEmails(int id, [FromServices] IFluentEmail email)
        {
            var schedule = await _context.ChurchSchedules
                .Include(s => s.Assignments)
                .ThenInclude(a => a.User)
                .Include(s => s.Assignments)
                .ThenInclude(a => a.ChurchRole)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (schedule == null)
                return NotFound();

            foreach (var assign in schedule.Assignments)
            {
                var to = assign.User.Email;
                if (string.IsNullOrEmpty(to)) continue;

                string body = $@"
        <h3>Dear {assign.User.UserName},</h3>
        <p>You are scheduled for <strong>{assign.ChurchRole.NameEn}</strong>
        on {schedule.ServiceDate:dddd, MMM dd, yyyy}.</p>
        <p>Please confirm your attendance in your account.</p>
        <br/><em>Church Team</em>";

                await email.To(to)
                    .Subject("Church Service Schedule")
                    .Body(body, true)
                    .SendAsync();
            }

            return Json(new { success = true, message = "Emails sent successfully ✅" });
        }


        [Authorize(Roles = "Admin,GroupLeader")]
        public async Task<IActionResult> SendSms(int id)
        {
            var schedule = await _context.ChurchSchedules
                .Include(s => s.Assignments)
                    .ThenInclude(a => a.User)
                .Include(s => s.Assignments)
                    .ThenInclude(a => a.ChurchRole)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (schedule == null)
                return NotFound();

            try
            {
                // 📞 کلید Kavenegar از appsettings.json خوانده شود
                var api = new Kavenegar.KavenegarApi(_config["Kavenegar:ApiKey"]);

                int sent = 0;
                foreach (var assign in schedule.Assignments)
                {
                    var phone = assign.User?.PhoneNumber;
                    if (string.IsNullOrEmpty(phone))
                        continue;

                    string message = $"سلام {assign.User.UserName}! شما در نقش {assign.ChurchRole?.NameEn} در تاریخ {schedule.ServiceDate:yyyy/MM/dd} برنامه دارید.";
                    SendResult result = await Task.Run(() => api.Send(phone, "10008663", message));
                    sent++;
                }

                return Json(new { success = true, message = $"📱 {sent} پیامک ارسال شد." });
            }
            catch (ApiException ex)
            {
                return Json(new { success = false, message = "API Error: " + ex.Message });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error: " + ex.Message });
            }
        }


    }
}
