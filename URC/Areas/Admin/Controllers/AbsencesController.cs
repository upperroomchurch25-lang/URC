using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using URC.Data;
using URC.Models;
using Microsoft.AspNetCore.Identity;

namespace URC.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class AbsencesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AbsencesController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // نمایش لیست غیبت‌های کاربر جاری
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var absences = await _context.Absences
                .Where(a => a.UserId == user.Id)
                .OrderByDescending(a => a.StartDate)
                .ToListAsync();

            return View(absences);
        }

        // فرم ثبت عدم حضور جدید
        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Absence model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");
            ModelState.Remove("User");

            if (ModelState.IsValid)
            {
                model.UserId = user.Id;
                model.CreatedAt = DateTime.Now;

                _context.Absences.Add(model);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            return View(model);
        }
    }
}


//using Microsoft.AspNetCore.Authorization;
//using Microsoft.AspNetCore.Identity;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.EntityFrameworkCore;
//using URC.Data;
//using URC.Models;

//namespace URC.Areas.Admin.Controllers
//{
//    [Area("Admin")]
//   // [Authorize(Roles = "Admin")]
//    [Authorize]

//    public class AbsencesController : Controller
//    {
//        private readonly ApplicationDbContext _context;
//        private readonly UserManager<ApplicationUser> _userManager;

//        public AbsencesController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
//        {
//            _context = context;
//            _userManager = userManager;
//        }

//        public IActionResult Create() => View();
//        [Area("Admin")]
//        [HttpPost]
//        public async Task<IActionResult> Create(Absence model)
//        {
//            var user = await _userManager.GetUserAsync(User);
//            if (user == null) return Unauthorized();

//            model.UserId = user.Id;
//            _context.Absences.Add(model);
//            await _context.SaveChangesAsync();

//            return RedirectToAction("MySchedule", "MySchedule", new { area = "Admin" });
//        }
//    }

//}

