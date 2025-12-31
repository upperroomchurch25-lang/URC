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
using URC.Services;
using Kavenegar.Exceptions;
using Kavenegar.Models;
using URC.Models.ViewModels;
using System.Data;

namespace URC.Areas.Admin.Controllers
{
    [Area("Admin")]

    public class ChurchSchedulesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly NotificationService _notificationService;
        private readonly IConfiguration _config;
        public ChurchSchedulesController(ApplicationDbContext context, IConfiguration config, NotificationService notificationService)
        {
            _context = context;
            _config = config;
            _notificationService = notificationService;
        }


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
                // 1️⃣ تنظیمات کلیسا
                var settings = await _context.ChurchSettings
                    .Include(s => s.Church)
                    .FirstOrDefaultAsync(s => s.IsActive);

                if (settings == null)
                    return Json(new { success = false, message = "⚙️ Please configure church settings first." });

                // 2️⃣ تاریخ بعدی خدمت
                // 🕓 تعیین تاریخ و ساعت دقیق خدمت
                DateTime baseDate = settings.ServiceDate.HasValue
                    ? settings.ServiceDate.Value
                    : DateTime.Today;

                TimeSpan startTime = settings.ServiceStartTime ?? new TimeSpan(10, 0, 0);

                // اگر تاریخ تنظیم‌شده گذشته باشد، برای روز/هفته بعد بساز
                DateTime nextServiceDate = baseDate.Date.Add(startTime);

                if (nextServiceDate < DateTime.Now)
                {
                    // اگر برنامه تکرارشونده هفتگی است
                    nextServiceDate = nextServiceDate.AddDays(7);
                }

                //  var nextServiceDate = GetNextServiceDate(settings.ServiceDate?.DayOfWeek ?? DayOfWeek.Saturday);

                if (await _context.ChurchSchedules.AnyAsync(s => s.ServiceDate.Date == nextServiceDate.Date))
                    return Json(new { success = false, message = $"📅 Schedule already exists for {nextServiceDate:dd MMM yyyy}." });

                // 3️⃣ ایجاد رکورد برنامه جدید
                var schedule = new ChurchSchedule
                {
                    ServiceDate = nextServiceDate,
                    IsConfirmed = false
                };
                _context.ChurchSchedules.Add(schedule);
                await _context.SaveChangesAsync();

                // 4️⃣ دریافت نقش‌ها
                var roles = await _context.ChurchRoles
                    .Where(r => r.IsActive)
                    .ToListAsync();

                if (!roles.Any())
                    return Json(new { success = false, message = "❗ No active roles found." });

                // 🔥 تقسیم نقش‌ها به دو دسته
                var nonRepeatRoles = roles.Where(r => r.IsNonRepeatable).ToList();
                var repeatableRoles = roles.Where(r => !r.IsNonRepeatable).ToList();

                // لیست کاربران استفاده‌شده در نقش‌های غیرتکراری
                var assignedUsers = new HashSet<string>();

                // تابع داخلی تخصیص نقش
                async Task AssignRoles(List<ChurchRole> roleList)
                {
                    foreach (var role in roleList)
                    {
                        var availableUsers = await _context.Users
                            .Include(u => u.UserRoles)
                            .Where(u =>
                                u.UserRoles.Any(ur => ur.RoleId == role.Id) &&
                                !assignedUsers.Contains(u.Id) &&
                                !_context.Absences.Any(a =>
                                    a.UserId == u.Id &&
                                    nextServiceDate >= a.StartDate &&
                                    nextServiceDate <= a.EndDate))
                            .ToListAsync();

                        if (!availableUsers.Any()) continue;

                        var histories = await _context.RoleAssignmentHistories
                            .Where(h => h.ChurchRoleId == role.Id)
                            .ToListAsync();

                        List<ApplicationUser> selected;

                        // ✅ حالت نقش وزن‌دار
                        if (role.UseWeight)
                        {
                            var userScores = new List<(ApplicationUser User, double Score)>();

                            foreach (var user in availableUsers)
                            {
                                var userRole = user.UserRoles.FirstOrDefault(ur => ur.RoleId == role.Id);
                                double weight = userRole?.Weight ?? 1.0;

                                int timesAssigned = await _context.ChurchScheduleAssignments
                                    .Include(a => a.ChurchSchedule)
                                    .CountAsync(a =>
                                        a.UserId == user.Id &&
                                        a.ChurchRoleId == role.Id &&
                                        a.ChurchSchedule.ServiceDate >= DateTime.Today.AddDays(-90)); // بازه سه ماهه

                                // 📊 فرمول امتیاز: وزن × فاکتور تعادل سابقه
                                double score = (weight * 2.0) / (1 + timesAssigned);

                                userScores.Add((user, score));
                            }

                            selected = userScores
                                .OrderByDescending(x => x.Score)
                                .ThenBy(x => histories.FirstOrDefault(h => h.UserId == x.User.Id)?.LastAssignedDate ?? DateTime.MinValue)
                                .ThenBy(_ => Guid.NewGuid())
                                .Take(role.RequiredCountPerService > 0 ? role.RequiredCountPerService : 1)
                                .Select(x => x.User)
                                .ToList();
                        }
                        else
                        {
                            // حالت بدون وزن
                            selected = availableUsers
                                .OrderBy(u => histories.FirstOrDefault(h => h.UserId == u.Id)?.LastAssignedDate ?? DateTime.MinValue)
                                .ThenBy(_ => Guid.NewGuid())
                                .Take(role.RequiredCountPerService > 0 ? role.RequiredCountPerService : 1)
                                .ToList();
                        }

                        // 📋 ثبت اعضای انتخاب‌شده
                        foreach (var user in selected)
                        {
                            if (role.IsNonRepeatable)
                                assignedUsers.Add(user.Id);

                            _context.ChurchScheduleAssignments.Add(new ChurchScheduleAssignment
                            {
                                ChurchScheduleId = schedule.Id,
                                UserId = user.Id,
                                ChurchRoleId = role.Id,
                                Status = AttendanceStatus.Pending,
                                ConfirmationToken = Guid.NewGuid().ToString() // لینک تأیید اختصاصی
                            });

                            var history = histories.FirstOrDefault(h => h.UserId == user.Id);
                            if (history == null)
                            {
                                _context.RoleAssignmentHistories.Add(new RoleAssignmentHistory
                                {
                                    UserId = user.Id,
                                    ChurchRoleId = role.Id,
                                    LastAssignedDate = DateTime.Now
                                });
                            }
                            else
                            {
                                history.LastAssignedDate = DateTime.Now;
                                _context.RoleAssignmentHistories.Update(history);
                            }
                        }
                    }
                }

                // 5️⃣ تخصیص نقش‌ها
                await AssignRoles(nonRepeatRoles);
                await AssignRoles(repeatableRoles);

                await _context.SaveChangesAsync();

                // 6️⃣ ارسال ایمیل خودکار تأیید حضور (بعد از ساخت برنامه)
                await _notificationService.SendReminderAsync(schedule, sendEmail: true, sendSms: false, logToDb: true, includeConfirmationLinks: true);

                return Json(new
                {
                    success = true,
                    message = $"✅ Schedule generated successfully and emails sent for {nextServiceDate:dddd, dd MMM yyyy}."
                });
            }
            catch (Exception ex)
            {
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

            // فقط کاربران فعال و غیر غایب
            var users = await _context.Users
                .Include(u => u.UserRoles)
                .Where(u => !_context.Absences.Any(a =>
                    a.UserId == u.Id &&
                    schedule.ServiceDate >= a.StartDate &&
                    schedule.ServiceDate <= a.EndDate))
                .ToListAsync();

            ViewBag.Users = users;
            ViewBag.Roles = await _context.ChurchRoles.Where(r => r.IsActive).ToListAsync();

            return View(schedule);
        }

        [HttpPost]
        [Authorize(Roles = "Admin,GroupLeader")]

        public async Task<IActionResult> UpdateAssignment(int assignmentId, string userId)
        {
            var assignment = await _context.ChurchScheduleAssignments
                .Include(a => a.ChurchRole)
                .FirstOrDefaultAsync(a => a.Id == assignmentId);

            if (assignment == null)
                return Json(new { success = false, message = "❌ Assignment not found." });

            // بررسی غیبت
            var schedule = await _context.ChurchSchedules.FindAsync(assignment.ChurchScheduleId);
            bool isAbsent = await _context.Absences.AnyAsync(a =>
                a.UserId == userId &&
                schedule.ServiceDate >= a.StartDate &&
                schedule.ServiceDate <= a.EndDate);

            if (isAbsent)
                return Json(new { success = false, message = "⚠️ This user is marked absent on that date." });

            // تغییر عضو
            assignment.UserId = userId;
            _context.Update(assignment);

            // ثبت در RoleAssignmentHistories
            var history = await _context.RoleAssignmentHistories
                .FirstOrDefaultAsync(h => h.UserId == userId && h.ChurchRoleId == assignment.ChurchRoleId);

            if (history == null)
            {
                _context.RoleAssignmentHistories.Add(new RoleAssignmentHistory
                {
                    UserId = userId,
                    ChurchRoleId = assignment.ChurchRoleId,
                    LastAssignedDate = DateTime.Now
                });
            }
            else
            {
                history.LastAssignedDate = DateTime.Now;
                _context.Update(history);
            }

            await _context.SaveChangesAsync();
            return Json(new { success = true, message = "✅ Member updated successfully." });
        }

        [HttpPost]
        [Authorize(Roles = "Admin,GroupLeader")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddAssignment(int scheduleId, int roleId, string userId)
        {
            try
            {
                // بررسی تکراری بودن
                var exists = await _context.ChurchScheduleAssignments
                    .AnyAsync(a => a.ChurchScheduleId == scheduleId && a.ChurchRoleId == roleId && a.UserId == userId);
                if (exists)
                    return Json(new { success = false, message = "⚠️ This user already assigned to this role." });

                // بررسی غیبت
                var schedule = await _context.ChurchSchedules.FindAsync(scheduleId);
                bool isAbsent = await _context.Absences.AnyAsync(a =>
                    a.UserId == userId &&
                    schedule.ServiceDate >= a.StartDate &&
                    schedule.ServiceDate <= a.EndDate);

                if (isAbsent)
                    return Json(new { success = false, message = "❌ This user is marked absent on that date." });
                var Token= Guid.NewGuid().ToString();
                _context.ChurchScheduleAssignments.Add(new ChurchScheduleAssignment
                {
                    ChurchScheduleId = scheduleId,
                    ChurchRoleId = roleId,
                    UserId = userId,
                    Status = AttendanceStatus.Pending,
                    ConfirmationToken= Token
                });

                // ثبت تاریخ نوبت
                _context.RoleAssignmentHistories.Add(new RoleAssignmentHistory
                {
                    UserId = userId,
                    ChurchRoleId = roleId,
                    LastAssignedDate = DateTime.Now
                });

                await _context.SaveChangesAsync();
                var baseUrl = _config["AppSettings:BaseUrl"]; // مثل https://urc.somee.com
                var confirmLink = $"{_config["AppSettings:BaseUrl"]}/ConfirmAttendance/{Token}";
                var User = await _context.Users.FindAsync( userId);
                var role = await _context.ChurchRoles.FindAsync(roleId);

                // 💌 متن HTML ایمیل
                string htmlBody = $@"
                    <h3>📅 Church Reminder</h3>
                    <p>Dear {User.FullName ?? User.UserName},</p>
                    <p>This is your personal reminder for the upcoming service:</p>
                    <ul>
                        <li><strong>Date:</strong> {schedule.ServiceDate:dddd, MMM dd}</li>
                        <li><strong>Time:</strong> {schedule.ServiceDate:HH:mm}</li>
                        <li><strong>Your Role:</strong> {role?.NameEn ?? "N/A"}</li>
                        <li><strong>نقش شما:</strong> {role?.NameFa ?? "N/A"}</li>
                    </ul>";

                string declineLink = $"{confirmLink}?status=absent";
                htmlBody += $@"
                    <p>Please confirm your attendance:</p>
                    <p>
                        <a href='{confirmLink}' 
                           style='background:#28a745;color:#fff;padding:10px 16px;border-radius:6px;text-decoration:none;'>✅ Confirm</a>
                        &nbsp;&nbsp;
                        <a href='{declineLink}' 
                           style='background:#dc3545;color:#fff;padding:10px 16px;border-radius:6px;text-decoration:none;'>❌ Decline</a>
                    </p>";
                
                htmlBody += "<p><em>— URC Church Team</em></p>";

                await _notificationService.SendCustomEmailAsync(
                    User.Email,
                    "⛪ New Schedule Assigned",
                    htmlBody);

                // await _notificationService.SendReminderAsync(schedule, sendEmail: true, sendSms: false, logToDb: true, includeConfirmationLinks: true);
                return Json(new { success = true, message = "✅ Member added successfully." });

            }

            catch (Exception ex)
            {
                // 👇 خطا را لاگ کن تا ببینیم دقیقا کجاست
                System.Diagnostics.Debug.WriteLine("🔥 Error in AddAssignment: " + ex);
                return Json(new
                {
                    success = false,
                    message = "❌ Internal Error: " + ex.Message
                });
            }
        }

// ✅ تأیید نهایی برنامه
[HttpPost]
[Authorize(Roles = "Admin,GroupLeader")]

public async Task<IActionResult> Confirm(int id, [FromServices] NotificationService _notificationService)
{
    var schedule = await _context.ChurchSchedules
        .Include(s => s.Assignments)
            .ThenInclude(a => a.User)
        .Include(s => s.Assignments)
            .ThenInclude(a => a.ChurchRole)
        .FirstOrDefaultAsync(s => s.Id == id);

    if (schedule == null)
        return Json(new { success = false, message = "❌ Schedule not found." });

    if (schedule.IsConfirmed)
        return Json(new { success = false, message = "✅ This schedule is already confirmed." });

    foreach (var a in schedule.Assignments)
    {
        // اگر هنوز Pending است، ولی غیبت نزده، بشود Present
        if (a.Status == AttendanceStatus.Pending)
        {
            a.Status = AttendanceStatus.Accepted;
        }
    }
    // 🔒 نهایی‌سازی برنامه
    schedule.IsConfirmed = true;
    _context.ChurchSchedules.Update(schedule);
    await _context.SaveChangesAsync();

    // ✉️ ارسال ایمیل و پیامک برای افراد حاضر در برنامه
    try
    {
        var (emails, sms, errors) = await _notificationService.SendReminderAsync(
            schedule,
            sendEmail: true,
            sendSms: false,
            logToDb: true
        );

        string message = $"✅ Schedule confirmed successfully. " +
                         $"📧 Emails sent: {emails}, 📱 SMS sent: {sms}";
        if (errors.Any())
            message += $" ⚠️ Errors: {string.Join(" | ", errors.Take(3))}";

        return Json(new { success = true, message });
    }
    catch (Exception ex)
    {
        return Json(new { success = false, message = "❌ Error sending notifications: " + ex.Message });
    }
}

[HttpPost]
public async Task<IActionResult> RemoveAssignment(int id)
{
    try
    {
        var assignment = await _context.ChurchScheduleAssignments.FindAsync(id);
        if (assignment == null)
            return Json(new { success = false, message = "❌ Assignment not found." });

        _context.ChurchScheduleAssignments.Remove(assignment);
        await _context.SaveChangesAsync();
                var schedule = await _context.ChurchSchedules.FindAsync(assignment.ChurchScheduleId);
                var User = await _context.Users.FindAsync(assignment.UserId);
                var role = await _context.ChurchRoles.FindAsync(assignment.ChurchRoleId);
                await _notificationService.SendCustomEmailAsync(
    User.Email,
    "❌ Schedule Update",
    $@"
        <h3>Dear {User.FullName},</h3>
        <p>You have been removed from the service scheduled on <strong>{schedule.ServiceDate:dddd, dd MMM yyyy}</strong>.</p>
        <p>Role: <strong>{role.NameEn}</strong></p>
        <p>If this was a mistake, please contact your group leader.</p>
        <hr/>
        <small>— URC Church Team</small>
    ");

                return Json(new { success = true, message = "🧍 Member removed successfully." });
    }
    catch (Exception ex)
    {
        return Json(new { success = false, message = "❌ " + ex.Message });
    }
}


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveRoleFromSchedule(int scheduleId, int roleId)
        {
            try
            {
                var assignments = await _context.ChurchScheduleAssignments
                    .Include(a => a.User)
                    .Include(a => a.ChurchRole)
                    .Include(a => a.ChurchSchedule)
                    .Where(a => a.ChurchScheduleId == scheduleId && a.ChurchRoleId == roleId)
                    .ToListAsync();

                if (!assignments.Any())
                    return Json(new { success = false, message = "⚠️ No members found for this role." });

                // اطلاعات لازم برای ایمیل قبل از حذف
                var scheduleDate = assignments.First().ChurchSchedule.ServiceDate;
                var roleName = assignments.First().ChurchRole?.NameEn ?? "N/A";

                // حذف نقش و اعضا
                _context.ChurchScheduleAssignments.RemoveRange(assignments);
                await _context.SaveChangesAsync();

                // ✉️ ارسال ایمیل لغو برای اعضا
                foreach (var a in assignments)
                {
                    if (string.IsNullOrEmpty(a.User?.Email)) continue;

                    string subject = $"❌ Role Cancelled - {roleName} ({scheduleDate:ddd, dd MMM})";
                    string body = $@"
                <h3>Dear {a.User.FullName ?? a.User.UserName},</h3>
                <p>The role <strong>{roleName}</strong> for the service on 
                <strong>{scheduleDate:dddd, dd MMM yyyy}</strong> has been <b>cancelled</b>.</p>
                <p>Thank you for your willingness to serve. We'll keep you informed for future schedules.</p>
                <hr/>
                <small>— URC Church Team</small>";

                    await _notificationService.SendCustomEmailAsync(a.User.Email, subject, body);
                }

                return Json(new { success = true, message = "🧩 Role and its members removed successfully. Emails sent." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "❌ " + ex.Message });
            }
        }


        //[HttpPost]
        //public async Task<IActionResult> RemoveRoleFromSchedule(int scheduleId, int roleId)
        //{
        //    try
        //    {
        //        var assignments = await _context.ChurchScheduleAssignments
        //            .Where(a => a.ChurchScheduleId == scheduleId && a.ChurchRoleId == roleId)
        //            .ToListAsync();

        //        if (!assignments.Any())
        //            return Json(new { success = false, message = "⚠️ No members found for this role." });

        //        _context.ChurchScheduleAssignments.RemoveRange(assignments);
        //        await _context.SaveChangesAsync();

        //        return Json(new { success = true, message = "🧩 Role and its members removed successfully." });
        //    }
        //    catch (Exception ex)
        //    {
        //        return Json(new { success = false, message = "❌ " + ex.Message });
        //    }
        //}

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteSchedule(int id)
        {
            try
            {
                var schedule = await _context.ChurchSchedules
                    .Include(s => s.Assignments)
                        .ThenInclude(a => a.User)
                    .Include(s => s.Assignments)
                        .ThenInclude(a => a.ChurchRole)
                    .FirstOrDefaultAsync(s => s.Id == id);

                if (schedule == null)
                    return Json(new { success = false, message = "❌ Schedule not found." });

                // ✉️ قبل از حذف ایمیل لغو برای همه اعضا
                foreach (var a in schedule.Assignments)
                {
                    if (string.IsNullOrEmpty(a.User?.Email)) continue;

                    string subject = $"❌ Service Cancelled - {schedule.ServiceDate:dddd, dd MMM yyyy}";
                    string body = $@"
                <h3>Dear {a.User.FullName ?? a.User.UserName},</h3>
                <p>The service scheduled for 
                <strong>{schedule.ServiceDate:dddd, dd MMM yyyy}</strong> 
                has been <b>cancelled</b>.</p>
                <p>Thank you for your service and understanding.</p>
                <hr/>
                <small>— URC Church Team</small>";

                    await _notificationService.SendCustomEmailAsync(a.User.Email, subject, body);
                }

                // حذف از دیتابیس
                _context.ChurchScheduleAssignments.RemoveRange(schedule.Assignments);
                _context.ChurchSchedules.Remove(schedule);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "🗓 Schedule deleted and cancellation emails sent." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "❌ " + ex.Message });
            }
        }

        //        [HttpPost]
        //public async Task<IActionResult> DeleteSchedule(int id)
        //{
        //    try
        //    {
        //        var schedule = await _context.ChurchSchedules
        //            .Include(s => s.Assignments)
        //            .FirstOrDefaultAsync(s => s.Id == id);

        //        if (schedule == null)
        //            return Json(new { success = false, message = "❌ Schedule not found." });

        //        _context.ChurchScheduleAssignments.RemoveRange(schedule.Assignments);
        //        _context.ChurchSchedules.Remove(schedule);
        //        await _context.SaveChangesAsync();

        //        return Json(new { success = true, message = "🗓 Schedule deleted successfully." });
        //    }
        //    catch (Exception ex)
        //    {
        //        return Json(new { success = false, message = "❌ " + ex.Message });
        //    }
        //}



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






[Authorize(Roles = "Admin,GroupLeader")]
[HttpPost]
public async Task<IActionResult> SendNotifications(int id, bool sendEmail, bool sendSms)
{
    var schedule = await _context.ChurchSchedules
        .Include(s => s.Assignments)
            .ThenInclude(a => a.User)
        .Include(s => s.Assignments)
            .ThenInclude(a => a.ChurchRole)
        .FirstOrDefaultAsync(s => s.Id == id);

    if (schedule == null)
        return Json(new { success = false, message = "Schedule not found ❌" });

    var result = await _notificationService.SendReminderAsync(schedule, sendEmail, sendSms, logToDb: true);

    return Json(new
    {
        success = true,
        message = $"✅ Sent {result.emailCount} emails, {result.smsCount} SMS. Errors: {result.errors.Count}"
    });
}
[Authorize(Roles = "Admin,GroupLeader")]
[HttpPost]
public async Task<IActionResult> SendEmail(int id)
{
    var schedule = await _context.ChurchSchedules
        .Include(s => s.Assignments)
            .ThenInclude(a => a.User)
        .Include(s => s.Assignments)
            .ThenInclude(a => a.ChurchRole)
        .FirstOrDefaultAsync(s => s.Id == id);

    if (schedule == null)
        return Json(new { success = false, message = "Schedule not found ❌" });

    var result = await _notificationService.SendReminderAsync(schedule, sendEmail: true, sendSms: false, logToDb: true);

    return Json(new { success = true, message = $"✅ {result.emailCount} emails sent. Errors: {result.errors.Count}" });
}

[Authorize(Roles = "Admin,GroupLeader")]
[HttpPost]
public async Task<IActionResult> SendSms(int id)
{
    var schedule = await _context.ChurchSchedules
        .Include(s => s.Assignments)
            .ThenInclude(a => a.User)
        .Include(s => s.Assignments)
            .ThenInclude(a => a.ChurchRole)
        .FirstOrDefaultAsync(s => s.Id == id);

    if (schedule == null)
        return Json(new { success = false, message = "Schedule not found ❌" });

    var result = await _notificationService.SendReminderAsync(schedule, sendEmail: false, sendSms: true, logToDb: true);

    return Json(new { success = true, message = $"📱 {result.smsCount} SMS sent. Errors: {result.errors.Count}" });
}


       


    }
}
