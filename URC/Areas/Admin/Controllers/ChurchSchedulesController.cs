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
        //public async Task<IActionResult> Generate()
        //{
        //    try
        //    {
        //        // 1️⃣ دریافت آخرین تنظیمات کلیسا
        //        var settings = await _context.ChurchSettings
        //            .Include(s => s.Church)
        //             .FirstOrDefaultAsync(s => s.IsActive);

        //        if (settings == null)
        //            return Json(new { success = false, message = "⚙️ Please configure church settings first." });

        //        // 2️⃣ محاسبه تاریخ خدمت بعدی
        //        var nextServiceDate = GetNextServiceDate(settings.ServiceDate?.DayOfWeek ?? DayOfWeek.Saturday);

        //        // جلوگیری از ایجاد تکراری
        //        if (await _context.ChurchSchedules.AnyAsync(s => s.ServiceDate.Date == nextServiceDate.Date))
        //            return Json(new { success = false, message = $"📅 Schedule already exists for {nextServiceDate:dd MMM yyyy}." });

        //        // 3️⃣ ایجاد برنامه جدید
        //        var schedule = new ChurchSchedule
        //        {
        //            ServiceDate = nextServiceDate,
        //            IsConfirmed = false
        //        };
        //        _context.ChurchSchedules.Add(schedule);
        //        await _context.SaveChangesAsync();

        //        // 4️⃣ دریافت نقش‌های فعال
        //        var roles = await _context.ChurchRoles
        //            .Where(r => r.IsActive && r.RequiredCountPerService > 0)
        //            .ToListAsync();

        //        if (!roles.Any())
        //            return Json(new { success = false, message = "❗ No active roles found." });

        //        // 5️⃣ تخصیص کاربران به نقش‌ها
        //        foreach (var role in roles)
        //        {
        //            var eligibleUsers = await _context.Users
        //                .Include(u => u.UserRoles)
        //                .Where(u =>
        //                    u.UserRoles.Any(ur => ur.RoleId == role.Id) &&
        //                    !_context.Absences.Any(a =>
        //                        a.UserId == u.Id &&
        //                        nextServiceDate >= a.StartDate &&
        //                        nextServiceDate <= a.EndDate))
        //                .ToListAsync();

        //            // اگر هیچ کاربر واجد شرایط نبود، نقش را رد کن
        //            if (!eligibleUsers.Any())
        //                continue;

        //            // انتخاب تصادفی به تعداد مورد نیاز
        //            var selectedUsers = eligibleUsers
        //                .OrderBy(u => Guid.NewGuid())
        //                .Take(role.RequiredCountPerService)
        //                .ToList();

        //            // افزودن به جدول Assignments
        //            foreach (var user in selectedUsers)
        //            {
        //                var assignment = new ChurchScheduleAssignment
        //                {
        //                    ChurchScheduleId = schedule.Id,
        //                    UserId = user.Id,
        //                    ChurchRoleId = role.Id,
        //                    Status = AttendanceStatus.Absent
        //                };
        //                _context.ChurchScheduleAssignments.Add(assignment);
        //            }
        //        }

        //        await _context.SaveChangesAsync();

        //        return Json(new
        //        {
        //            success = true,
        //            message = $"✅ Schedule generated for {nextServiceDate:dddd, dd MMM yyyy}."
        //        });
        //    }
        //    catch (Exception ex)
        //    {
        //        // برگشت خطا برای بررسی در مرورگر
        //        return Json(new { success = false, message = "❌ " + ex.Message });
        //    }
        //}
        [Authorize(Roles = "Admin,GroupLeader")]
        [HttpPost]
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
                var nextServiceDate = GetNextServiceDate(settings.ServiceDate?.DayOfWeek ?? DayOfWeek.Saturday);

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

                // 🔥 تقسیم نقش‌ها به دو دسته
                var nonRepeatRoles = roles.Where(r => r.IsNonRepeatable).ToList();
                var repeatableRoles = roles.Where(r => !r.IsNonRepeatable).ToList();

                // لیست کاربران استفاده‌شده در نقش‌های غیرتکراری
                var assignedUsers = new HashSet<string>();

                // 5️⃣ تابع داخلی برای تخصیص نقش‌ها
                async Task AssignRoles(List<ChurchRole> roleList)
                {
                    foreach (var role in roleList)
                    {
                        var availableUsers = await _context.Users
                            .Include(u => u.UserRoles)
                            .Where(u =>
                                u.UserRoles.Any(ur => ur.RoleId == role.Id) &&
                                !assignedUsers.Contains(u.Id) && // جلوگیری از تکرار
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
                                        a.ChurchSchedule.ServiceDate >= DateTime.Today.AddDays(-60));

                                double score = (weight * 2) / (1 + timesAssigned);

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
                            selected = availableUsers
                                .OrderBy(u => histories.FirstOrDefault(h => h.UserId == u.Id)?.LastAssignedDate ?? DateTime.MinValue)
                                .ThenBy(_ => Guid.NewGuid())
                                .Take(role.RequiredCountPerService > 0 ? role.RequiredCountPerService : 1)
                                .ToList();
                        }

                        foreach (var user in selected)
                        {
                            // اگر نقش غیرتکراری است → کاربر را قفل کن
                            if (role.IsNonRepeatable)
                                assignedUsers.Add(user.Id);

                            _context.ChurchScheduleAssignments.Add(new ChurchScheduleAssignment
                            {
                                ChurchScheduleId = schedule.Id,
                                UserId = user.Id,
                                ChurchRoleId = role.Id,
                                Status = AttendanceStatus.Pending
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

                // 6️⃣ اول نقش‌های غیرتکراری
                await AssignRoles(nonRepeatRoles);

                // 7️⃣ بعد نقش‌های قابل تکرار
                await AssignRoles(repeatableRoles);

                await _context.SaveChangesAsync();

                return Json(new
                {
                    success = true,
                    message = $"✅ Schedule generated successfully for {nextServiceDate:dddd, dd MMM yyyy}."
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "❌ " + ex.Message });
            }
        }

        //public async Task<IActionResult> Generate()
        //{
        //    try
        //    {
        //        // 1️⃣ تنظیمات کلیسا
        //        var settings = await _context.ChurchSettings
        //            .Include(s => s.Church)
        //            .FirstOrDefaultAsync(s => s.IsActive);

        //        if (settings == null)
        //            return Json(new { success = false, message = "⚙️ Please configure church settings first." });

        //        // 2️⃣ تاریخ بعدی خدمت
        //        var nextServiceDate = GetNextServiceDate(settings.ServiceDate?.DayOfWeek ?? DayOfWeek.Saturday);

        //        if (await _context.ChurchSchedules.AnyAsync(s => s.ServiceDate.Date == nextServiceDate.Date))
        //            return Json(new { success = false, message = $"📅 Schedule already exists for {nextServiceDate:dd MMM yyyy}." });

        //        // 3️⃣ ایجاد رکورد برنامه جدید
        //        var schedule = new ChurchSchedule
        //        {
        //            ServiceDate = nextServiceDate,
        //            IsConfirmed = false
        //        };
        //        _context.ChurchSchedules.Add(schedule);
        //        await _context.SaveChangesAsync();

        //        // 4️⃣ دریافت نقش‌های فعال
        //        var roles = await _context.ChurchRoles
        //            .Where(r => r.IsActive && (r.RequiredMen > 0 || r.RequiredWomen > 0 || r.RequiredCountPerService > 0))
        //            .ToListAsync();

        //        if (!roles.Any())
        //            return Json(new { success = false, message = "❗ No active roles found." });

        //        // 5️⃣ تخصیص اعضا برای هر نقش
        //        //foreach (var role in roles)
        //        //{
        //        //    // لیست کاربران واجد شرایط برای این نقش
        //        //    var availableUsers = await _context.Users
        //        //        .Include(u => u.UserRoles)
        //        //        .Where(u =>
        //        //            u.UserRoles.Any(ur => ur.RoleId == role.Id) &&
        //        //            !_context.Absences.Any(a =>
        //        //                a.UserId == u.Id &&
        //        //                nextServiceDate >= a.StartDate &&
        //        //                nextServiceDate <= a.EndDate))
        //        //        .ToListAsync();

        //        //    if (!availableUsers.Any()) continue;

        //        //    // سوابق نوبت‌دهی
        //        //    var histories = await _context.RoleAssignmentHistories
        //        //        .Where(h => h.ChurchRoleId == role.Id)
        //        //        .ToListAsync();

        //        //    List<ApplicationUser> selected = new();

        //        //    // ✅ حالت 1: اگر جنسیت مهم نیست
        //        //    if (role.RequiredMen == 0 && role.RequiredWomen == 0)
        //        //    {
        //        //        int totalRequired = role.RequiredCountPerService > 0 ? role.RequiredCountPerService : 1;

        //        //        selected = availableUsers
        //        //            .OrderBy(u => histories.FirstOrDefault(h => h.UserId == u.Id)?.LastAssignedDate ?? DateTime.MinValue)
        //        //            .ThenBy(_ => Guid.NewGuid())
        //        //            .Take(totalRequired)
        //        //            .ToList();
        //        //    }
        //        //    else
        //        //    {
        //        //        // ✅ حالت 2: بر اساس جنسیت
        //        //        var men = availableUsers
        //        //            .Where(u => u.Gender == Gender.Male)
        //        //            .OrderBy(u => histories.FirstOrDefault(h => h.UserId == u.Id)?.LastAssignedDate ?? DateTime.MinValue)
        //        //            .ThenBy(_ => Guid.NewGuid())
        //        //            .Take(role.RequiredMen)
        //        //            .ToList();

        //        //        var women = availableUsers
        //        //            .Where(u => u.Gender == Gender.Female)
        //        //            .OrderBy(u => histories.FirstOrDefault(h => h.UserId == u.Id)?.LastAssignedDate ?? DateTime.MinValue)
        //        //            .ThenBy(_ => Guid.NewGuid())
        //        //            .Take(role.RequiredWomen)
        //        //            .ToList();

        //        //        selected = men.Concat(women).ToList();
        //        //    }

        //        //    // 📌 ثبت اعضای انتخاب‌شده در برنامه
        //        //    foreach (var user in selected)
        //        //    {
        //        //        _context.ChurchScheduleAssignments.Add(new ChurchScheduleAssignment
        //        //        {
        //        //            ChurchScheduleId = schedule.Id,
        //        //            UserId = user.Id,
        //        //            ChurchRoleId = role.Id,
        //        //            Status = AttendanceStatus.Pending
        //        //        });

        //        //        // 🕓 به‌روزرسانی تاریخ آخرین نوبت کاربر در آن نقش
        //        //        var history = histories.FirstOrDefault(h => h.UserId == user.Id);
        //        //        if (history == null)
        //        //        {
        //        //            _context.RoleAssignmentHistories.Add(new RoleAssignmentHistory
        //        //            {
        //        //                UserId = user.Id,
        //        //                ChurchRoleId = role.Id,
        //        //                LastAssignedDate = DateTime.Now
        //        //            });
        //        //        }
        //        //        else
        //        //        {
        //        //            history.LastAssignedDate = DateTime.Now;
        //        //            _context.RoleAssignmentHistories.Update(history);
        //        //        }
        //        //    }
        //        //}

        //        // 5️⃣ تخصیص اعضا برای هر نقش
        //        // 5️⃣ تخصیص اعضا برای هر نقش
        //        foreach (var role in roles)
        //        {
        //            var availableUsers = await _context.Users
        //                .Include(u => u.UserRoles)
        //                .Where(u =>
        //                    u.UserRoles.Any(ur => ur.RoleId == role.Id) &&
        //                    !_context.Absences.Any(a =>
        //                        a.UserId == u.Id &&
        //                        nextServiceDate >= a.StartDate &&
        //                        nextServiceDate <= a.EndDate))
        //                .ToListAsync();

        //            if (!availableUsers.Any()) continue;

        //            var histories = await _context.RoleAssignmentHistories
        //                .Where(h => h.ChurchRoleId == role.Id)
        //                .ToListAsync();

        //            List<ApplicationUser> selected;

        //            if (role.UseWeight)
        //            {
        //                // ✅ حالت ۱: نقش وزن‌دار (مثل Leader, Music)
        //                var userScores = new List<(ApplicationUser User, double Score)>();

        //                foreach (var user in availableUsers)
        //                {
        //                    var userRole = user.UserRoles.FirstOrDefault(ur => ur.RoleId == role.Id);
        //                    double weight = userRole?.Weight ?? 1.0;

        //                    int timesAssigned = await _context.ChurchScheduleAssignments
        //                        .Include(a => a.ChurchSchedule)
        //                        .CountAsync(a =>
        //                            a.UserId == user.Id &&
        //                            a.ChurchRoleId == role.Id &&
        //                            a.ChurchSchedule.ServiceDate >= DateTime.Today.AddDays(-60));

        //                    // فرمول جدید بر اساس وزن
        //                    double score = (weight * 2) / (1 + timesAssigned);

        //                    userScores.Add((user, score));
        //                }

        //                selected = userScores
        //                    .OrderByDescending(x => x.Score)
        //                    .ThenBy(x => histories.FirstOrDefault(h => h.UserId == x.User.Id)?.LastAssignedDate ?? DateTime.MinValue)
        //                    .ThenBy(_ => Guid.NewGuid())
        //                    .Take(role.RequiredCountPerService > 0 ? role.RequiredCountPerService : 1)
        //                    .Select(x => x.User)
        //                    .ToList();
        //            }
        //            else
        //            {
        //                // ✅ حالت ۲: نقش معمولی (بدون وزن)
        //                selected = availableUsers
        //                    .OrderBy(u => histories.FirstOrDefault(h => h.UserId == u.Id)?.LastAssignedDate ?? DateTime.MinValue)
        //                    .ThenBy(_ => Guid.NewGuid())
        //                    .Take(role.RequiredCountPerService > 0 ? role.RequiredCountPerService : 1)
        //                    .ToList();
        //            }

        //            // 📌 ثبت اعضای انتخاب‌شده
        //            foreach (var user in selected)
        //            {
        //                _context.ChurchScheduleAssignments.Add(new ChurchScheduleAssignment
        //                {
        //                    ChurchScheduleId = schedule.Id,
        //                    UserId = user.Id,
        //                    ChurchRoleId = role.Id,
        //                    Status = AttendanceStatus.Pending
        //                });

        //                var history = histories.FirstOrDefault(h => h.UserId == user.Id);
        //                if (history == null)
        //                {
        //                    _context.RoleAssignmentHistories.Add(new RoleAssignmentHistory
        //                    {
        //                        UserId = user.Id,
        //                        ChurchRoleId = role.Id,
        //                        LastAssignedDate = DateTime.Now
        //                    });
        //                }
        //                else
        //                {
        //                    history.LastAssignedDate = DateTime.Now;
        //                    _context.RoleAssignmentHistories.Update(history);
        //                }
        //            }
        //        }



        //        await _context.SaveChangesAsync();

        //        return Json(new
        //        {
        //            success = true,
        //            message = $"✅ Schedule generated successfully for {nextServiceDate:dddd, dd MMM yyyy}."
        //        });
        //    }
        //    catch (Exception ex)
        //    {
        //        return Json(new { success = false, message = "❌ " + ex.Message });
        //    }
        //}


        //public async Task<IActionResult> Generate()
        //{
        //    try
        //    {
        //        // 1️⃣ تنظیمات فعال کلیسا
        //        var settings = await _context.ChurchSettings
        //            .Include(s => s.Church)
        //            .FirstOrDefaultAsync(s => s.IsActive);

        //        if (settings == null)
        //            return Json(new { success = false, message = "⚙️ Please configure church settings first." });

        //        // 2️⃣ محاسبه تاریخ بعدی خدمت
        //        var nextServiceDate = GetNextServiceDate(settings.ServiceDate?.DayOfWeek ?? DayOfWeek.Saturday);

        //        if (await _context.ChurchSchedules.AnyAsync(s => s.ServiceDate.Date == nextServiceDate.Date))
        //            return Json(new { success = false, message = $"📅 Schedule already exists for {nextServiceDate:dd MMM yyyy}." });

        //        // 3️⃣ ایجاد رکورد برنامه جدید
        //        var schedule = new ChurchSchedule
        //        {
        //            ServiceDate = nextServiceDate,
        //            IsConfirmed = false
        //        };
        //        _context.ChurchSchedules.Add(schedule);
        //        await _context.SaveChangesAsync();

        //        // 4️⃣ دریافت نقش‌های فعال
        //        var roles = await _context.ChurchRoles
        //            .Where(r => r.IsActive && (r.RequiredMen > 0 || r.RequiredWomen > 0))
        //            .ToListAsync();

        //        if (!roles.Any())
        //            return Json(new { success = false, message = "❗ No active roles found." });

        //        // 5️⃣ تخصیص کاربران بر اساس جنسیت
        //        foreach (var role in roles)
        //        {
        //            var availableUsers = await _context.Users
        //                .Include(u => u.UserRoles)
        //                .Where(u =>
        //                    u.UserRoles.Any(ur => ur.RoleId == role.Id) &&
        //                    !_context.Absences.Any(a =>
        //                        a.UserId == u.Id &&
        //                        nextServiceDate >= a.StartDate &&
        //                        nextServiceDate <= a.EndDate))
        //                .ToListAsync();

        //            if (!availableUsers.Any()) continue;

        //            // انتخاب آقایان
        //            var men = availableUsers
        //                .Where(u => u.Gender == Gender.Male)
        //                .OrderBy(_ => Guid.NewGuid())
        //                .Take(role.RequiredMen)
        //                .ToList();

        //            // انتخاب خانم‌ها
        //            var women = availableUsers
        //                .Where(u => u.Gender == Gender.Female)
        //                .OrderBy(_ => Guid.NewGuid())
        //                .Take(role.RequiredWomen)
        //                .ToList();

        //            // ترکیب نهایی انتخاب‌شده‌ها
        //            var selected = men.Concat(women).ToList();

        //            foreach (var user in selected)
        //            {
        //                _context.ChurchScheduleAssignments.Add(new ChurchScheduleAssignment
        //                {
        //                    ChurchScheduleId = schedule.Id,
        //                    UserId = user.Id,
        //                    ChurchRoleId = role.Id,
        //                    Status = AttendanceStatus.Pending
        //                });
        //            }
        //        }

        //        await _context.SaveChangesAsync();

        //        return Json(new
        //        {
        //            success = true,
        //            message = $"✅ Schedule generated for {nextServiceDate:dddd, dd MMM yyyy}."
        //        });
        //    }
        //    catch (Exception ex)
        //    {
        //        return Json(new { success = false, message = "❌ " + ex.Message });
        //    }
        //}

        // تابع کمکی برای تعیین تاریخ خدمت بعدی
        private DateTime GetNextServiceDate(DayOfWeek serviceDay)
        {
            var today = DateTime.Today;
            int daysUntilService = ((int)serviceDay - (int)today.DayOfWeek + 7) % 7;
            if (daysUntilService == 0)
                daysUntilService = 7;
            return today.AddDays(daysUntilService);
        }


        //[Authorize(Roles = "Admin,GroupLeader")]
        //// GET: Admin/ChurchSchedules/Edit/5
        //public async Task<IActionResult> Edit(int id)
        //{
        //    var schedule = await _context.ChurchSchedules
        //        .Include(s => s.Assignments)
        //        .ThenInclude(a => a.User)
        //        .Include(s => s.Assignments)
        //        .ThenInclude(a => a.ChurchRole)
        //        .FirstOrDefaultAsync(s => s.Id == id);

        //    if (schedule == null)
        //        return NotFound();

        //    ViewBag.Roles = await _context.ChurchRoles.Where(r => r.IsActive).ToListAsync();
        //    ViewBag.Users = await _context.Users.ToListAsync();

        //    return View(schedule);
        //}
        //[Authorize(Roles = "Admin,GroupLeader")]
        //// POST: Admin/ChurchSchedules/Edit
        //[HttpPost]
        //public async Task<IActionResult> UpdateAssignment(int assignmentId, string userId)
        //{
        //    var assignment = await _context.ChurchScheduleAssignments.FindAsync(assignmentId);
        //    if (assignment == null) return Json(new { success = false });

        //    assignment.UserId = userId;
        //    await _context.SaveChangesAsync();

        //    return Json(new { success = true });
        //}

        //[HttpPost]
        //public async Task<IActionResult> ConfirmSchedule(int id)
        //{
        //    var schedule = await _context.ChurchSchedules
        //        .Include(s => s.Assignments)
        //        .ThenInclude(a => a.User)
        //        .FirstOrDefaultAsync(s => s.Id == id);

        //    if (schedule == null)
        //        return NotFound();

        //    foreach (var a in schedule.Assignments)
        //    {
        //        // اگر هنوز Pending است ولی تایید نهایی شد → تبدیل به Accepted
        //        if (a.Status == AttendanceStatus.Pending)
        //            a.Status = AttendanceStatus.Accepted;

        //        // اگر کاربر در Absence بود → System Absent شود
        //        bool absent = await _context.Absences.AnyAsync(x =>
        //            x.UserId == a.UserId &&
        //            schedule.ServiceDate >= x.StartDate &&
        //            schedule.ServiceDate <= x.EndDate);

        //        if (absent)
        //            a.Status = AttendanceStatus.SystemAbsent;
        //    }

        //    schedule.IsConfirmed = true;
        //    await _context.SaveChangesAsync();

        //    return RedirectToAction(nameof(Index));
        //}


        //[Authorize(Roles = "Admin,GroupLeader")]
        //// POST: Confirm schedule
        //[HttpPost]
        //public async Task<IActionResult> Confirm(int id)
        //{
        //    var schedule = await _context.ChurchSchedules
        //        .Include(s => s.Assignments)
        //        .ThenInclude(a => a.User)
        //        .Include(s => s.Assignments)
        //        .ThenInclude(a => a.ChurchRole)
        //        .FirstOrDefaultAsync(s => s.Id == id);

        //    if (schedule == null)
        //        return Json(new { success = false, message = "Schedule not found" });

        //    schedule.IsConfirmed = true;
        //    await _context.SaveChangesAsync();

        //    // ارسال اعلان به همه کاربران
        //    foreach (var a in schedule.Assignments)
        //    {
        //        // این بخش فعلاً فقط برای نمایش است
        //        Console.WriteLine($"Notify {a.User.Email} - You are assigned for {a.ChurchRole.NameEn} on {schedule.ServiceDate:dddd, dd MMM}");
        //        // در آینده می‌تونه با Email/SMS API جایگزین بشه
        //    }

        //    return Json(new { success = true, message = "Schedule confirmed and notifications sent!" });
        //}
 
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

            _context.ChurchScheduleAssignments.Add(new ChurchScheduleAssignment
            {
                ChurchScheduleId = scheduleId,
                ChurchRoleId = roleId,
                UserId = userId,
                Status = AttendanceStatus.Pending
            });

            // ثبت تاریخ نوبت
            _context.RoleAssignmentHistories.Add(new RoleAssignmentHistory
            {
                UserId = userId,
                ChurchRoleId = roleId,
                LastAssignedDate = DateTime.Now
            });

            await _context.SaveChangesAsync();
            return Json(new { success = true, message = "✅ Member added successfully." });
        }


        //public async Task<IActionResult> Edit(int id)
        //{
        //    var schedule = await _context.ChurchSchedules
        //        .Include(s => s.Assignments)
        //            .ThenInclude(a => a.User)
        //        .Include(s => s.Assignments)
        //            .ThenInclude(a => a.ChurchRole)
        //        .FirstOrDefaultAsync(s => s.Id == id);

        //    if (schedule == null)
        //        return NotFound();

        //    ViewBag.Roles = await _context.ChurchRoles.Where(r => r.IsActive).ToListAsync();
        //    ViewBag.Users = await _context.Users.ToListAsync();

        //    return View(schedule);
        //}
        //[Authorize(Roles = "Admin,GroupLeader")]

        //[HttpPost]
        //public async Task<IActionResult> UpdateAssignment(int assignmentId, string userId)
        //{
        //    var assignment = await _context.ChurchScheduleAssignments.FindAsync(assignmentId);
        //    if (assignment == null) return Json(new { success = false });

        //    assignment.UserId = userId;
        //    await _context.SaveChangesAsync();

        //    return Json(new { success = true });
        //}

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

                return Json(new { success = true, message = "🧍 Member removed successfully." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "❌ " + ex.Message });
            }
        }


        [HttpPost]
        public async Task<IActionResult> RemoveRoleFromSchedule(int scheduleId, int roleId)
        {
            try
            {
                var assignments = await _context.ChurchScheduleAssignments
                    .Where(a => a.ChurchScheduleId == scheduleId && a.ChurchRoleId == roleId)
                    .ToListAsync();

                if (!assignments.Any())
                    return Json(new { success = false, message = "⚠️ No members found for this role." });

                _context.ChurchScheduleAssignments.RemoveRange(assignments);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "🧩 Role and its members removed successfully." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "❌ " + ex.Message });
            }
        }


        [HttpPost]
        public async Task<IActionResult> DeleteSchedule(int id)
        {
            try
            {
                var schedule = await _context.ChurchSchedules
                    .Include(s => s.Assignments)
                    .FirstOrDefaultAsync(s => s.Id == id);

                if (schedule == null)
                    return Json(new { success = false, message = "❌ Schedule not found." });

                _context.ChurchScheduleAssignments.RemoveRange(schedule.Assignments);
                _context.ChurchSchedules.Remove(schedule);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "🗓 Schedule deleted successfully." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "❌ " + ex.Message });
            }
        }


        //public async Task<IActionResult> ConfirmSchedule(int id)
        //{
        //    var schedule = await _context.ChurchSchedules
        //        .Include(s => s.Assignments)
        //            .ThenInclude(a => a.User)
        //        .FirstOrDefaultAsync(s => s.Id == id);

        //    if (schedule == null)
        //        return NotFound();

        //    foreach (var a in schedule.Assignments)
        //    {
        //        bool absent = await _context.Absences.AnyAsync(x =>
        //            x.UserId == a.UserId &&
        //            schedule.ServiceDate >= x.StartDate &&
        //            schedule.ServiceDate <= x.EndDate);

        //        if (absent)
        //            a.Status = AttendanceStatus.SystemAbsent;
        //        else if (a.Status == AttendanceStatus.Pending)
        //            a.Status = AttendanceStatus.Accepted;
        //    }

        //    schedule.IsConfirmed = true;
        //    await _context.SaveChangesAsync();

        //    return RedirectToAction(nameof(Index));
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


        //public async Task<IActionResult> SendEmails(int id, [FromServices] IFluentEmail email)
        //{
        //    var schedule = await _context.ChurchSchedules
        //        .Include(s => s.Assignments)
        //        .ThenInclude(a => a.User)
        //        .Include(s => s.Assignments)
        //        .ThenInclude(a => a.ChurchRole)
        //        .FirstOrDefaultAsync(s => s.Id == id);

        //    if (schedule == null)
        //        return NotFound();

        //    foreach (var assign in schedule.Assignments)
        //    {
        //        var to = assign.User.Email;
        //        if (string.IsNullOrEmpty(to)) continue;

        //        string body = $@"
        //<h3>Dear {assign.User.UserName},</h3>
        //<p>You are scheduled for <strong>{assign.ChurchRole.NameEn}</strong>
        //on {schedule.ServiceDate:dddd, MMM dd, yyyy}.</p>
        //<p>Please confirm your attendance in your account.</p>
        //<br/><em>Church Team</em>";

        //        await email.To(to)
        //            .Subject("Church Service Schedule")
        //            .Body(body, true)
        //            .SendAsync();
        //    }

        //    return Json(new { success = true, message = "Emails sent successfully ✅" });
        //}


        //[Authorize(Roles = "Admin,GroupLeader")]
        //public async Task<IActionResult> SendSms(int id)
        //{
        //    var schedule = await _context.ChurchSchedules
        //        .Include(s => s.Assignments)
        //            .ThenInclude(a => a.User)
        //        .Include(s => s.Assignments)
        //            .ThenInclude(a => a.ChurchRole)
        //        .FirstOrDefaultAsync(s => s.Id == id);

        //    if (schedule == null)
        //        return NotFound();

        //    try
        //    {
        //        // 📞 کلید Kavenegar از appsettings.json خوانده شود
        //        var api = new Kavenegar.KavenegarApi(_config["Kavenegar:ApiKey"]);

        //        int sent = 0;
        //        foreach (var assign in schedule.Assignments)
        //        {
        //            var phone = assign.User?.PhoneNumber;
        //            if (string.IsNullOrEmpty(phone))
        //                continue;

        //            string message = $"سلام {assign.User.UserName}! شما در نقش {assign.ChurchRole?.NameEn} در تاریخ {schedule.ServiceDate:yyyy/MM/dd} برنامه دارید.";
        //            SendResult result = await Task.Run(() => api.Send(phone, "10008663", message));
        //            sent++;
        //        }

        //        return Json(new { success = true, message = $"📱 {sent} پیامک ارسال شد." });
        //    }
        //    catch (ApiException ex)
        //    {
        //        return Json(new { success = false, message = "API Error: " + ex.Message });
        //    }
        //    catch (Exception ex)
        //    {
        //        return Json(new { success = false, message = "Error: " + ex.Message });
        //    }
        //}


    }
}
