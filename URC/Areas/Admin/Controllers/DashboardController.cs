using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using URC.Data;
using URC.Models;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using URC.Data;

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
            ViewBag.UsersCount = await _context.Users.CountAsync();
            ViewBag.RolesCount = await _context.ChurchRoles.CountAsync();
            ViewBag.EventsCount = await _context.Events.CountAsync();
            ViewBag.AbsencesCount = await _context.Absences.CountAsync();

            // آمار حضور و غیاب
            ViewBag.PresentCount = await _context.ChurchScheduleAssignments.CountAsync(a => a.Status == AttendanceStatus.Accepted);
            ViewBag.AbsentCount = await _context.ChurchScheduleAssignments.CountAsync(a => a.Status == AttendanceStatus.Absent);

            // نقش‌ها
            ViewBag.RoleNames = _context.ChurchRoles.Select(r => r.NameEn).ToList();
            ViewBag.RoleCounts = _context.ChurchRoles
                .Select(r => _context.UserRoles.Count(ur => ur.RoleId == r.Id))
                .ToList();

            return View();
            //// آمارها
            //var membersCount = await _context.Users.CountAsync();
            //var rolesCount = await _context.ChurchRoles.CountAsync();
            //var eventsCount = await _context.Events.CountAsync();
            //var absencesCount = await _context.Absences.CountAsync(); // اگر جدول غیبت داری

            //// برای نمودار نقش‌ها
            //var roleNames = await _context.ChurchRoles.Select(r => r.NameEn).ToListAsync();
            //var roleCounts = new List<int>();

            //foreach (var role in _context.ChurchRoles)
            //{
            //    var assigned = _context.ChurchScheduleAssignments.Count(a => a.ChurchRoleId == role.Id);
            //    roleCounts.Add(assigned);
            //}

            //ViewBag.MembersCount = membersCount;
            //ViewBag.RolesCount = rolesCount;
            //ViewBag.EventsCount = eventsCount;
            //ViewBag.AbsencesCount = absencesCount;
            //ViewBag.RoleNames = roleNames;
            //ViewBag.RoleCounts = roleCounts;

            //var lang = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            //ViewBag.Lang = lang;

            //return View();
        }
    }
}
