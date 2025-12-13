using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using URC.Data;

namespace URC.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class ChurchCalendarController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ChurchCalendarController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index() => View();

        // 📅 API برای FullCalendar
        [HttpGet]
        public async Task<IActionResult> GetSchedules()
        {
            var schedules = await _context.ChurchSchedules
                .Include(s => s.Assignments)
                .ThenInclude(a => a.User)
                .Include(s => s.Assignments)
                .ThenInclude(a => a.ChurchRole)
                .ToListAsync();

            var events = schedules.Select(s => new
            {
                id = s.Id,
                title = s.IsConfirmed ? "✅ Confirmed Service" : "⏳ Pending Service",
                start = s.ServiceDate.ToString("yyyy-MM-dd"),
                color = s.IsConfirmed ? "#28a745" : "#ffc107"
            });

            return Json(events);
        }

        // 📋 جزئیات روز
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var schedule = await _context.ChurchSchedules
                .Include(s => s.Assignments)
                .ThenInclude(a => a.User)
                .Include(s => s.Assignments)
                .ThenInclude(a => a.ChurchRole)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (schedule == null)
                return NotFound();

            return PartialView("_ScheduleDetailsPartial", schedule);
        }
    }
}
