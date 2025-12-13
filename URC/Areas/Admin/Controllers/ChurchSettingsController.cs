using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using URC.Data;
using URC.Models;

namespace URC.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class ChurchSettingsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ChurchSettingsController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            ViewBag.Churches = await _context.Churches.ToListAsync();
            return View(new ChurchSettings());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ChurchSettings model)
        {
            // اول کلیسا رو بر اساس ChurchId پیدا کن
            var church = await _context.Churches.FindAsync(model.ChurchId);

            if (church == null)
            {
                ModelState.AddModelError("ChurchId", "Please select a valid church.");
            }
            else
            {
                // اینجا قبل از Validate مقداردهی کن
                model.Church = church;
                model.ChurchName = church.Name;
                model.Location = $"{church.City} - {church.Address}".Trim();
            }

            // حالا ModelState رو چک کن
            if (!ModelState.IsValid)
            {
                ViewBag.Churches = await _context.Churches.ToListAsync();
                return View(model);
            }

            // تنظیمات قبلی رو غیرفعال کن
            if (model.IsActive)
            {
                var old = await _context.ChurchSettings.Where(c => c.IsActive).ToListAsync();
                foreach (var s in old)
                    s.IsActive = false;
            }

            _context.ChurchSettings.Add(model);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }


        public async Task<IActionResult> Index()
        {
            var settings = await _context.ChurchSettings
                .Include(c => c.Church)
                .OrderByDescending(c => c.CreatedDate)
                .ToListAsync();

            return View(settings);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var setting = await _context.ChurchSettings.FindAsync(id);
            if (setting != null)
            {
                _context.ChurchSettings.Remove(setting);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }


        //public async Task<IActionResult> Index()
        //{
        //    var list = await _context.ChurchSettings
        //        .Include(c => c.Church)
        //        .OrderByDescending(c => c.CreatedDate)
        //        .ToListAsync();
        //    return View(list);
        //}
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var setting = await _context.ChurchSettings
                .Include(c => c.Church)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (setting == null)
                return NotFound();

            ViewBag.Churches = await _context.Churches.ToListAsync();
            return View(setting);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ChurchSettings model)
        {
            if (id != model.Id)
                return NotFound();

            // پیدا کردن کلیسای مرتبط
            var church = await _context.Churches.FindAsync(model.ChurchId);
            if (church == null)
            {
                ModelState.AddModelError("ChurchId", "Please select a valid church.");
            }
            else
            {
                // پر کردن Navigation Property و سایر فیلدها
                model.Church = church;
                model.ChurchName = church.Name;
                model.Location = $"{church.City} - {church.Address}".Trim();
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Churches = await _context.Churches.ToListAsync();
                return View(model);
            }

            try
            {
                // اطمینان از اینکه فقط یکی فعال است
                if (model.IsActive)
                {
                    var all = await _context.ChurchSettings.ToListAsync();
                    foreach (var s in all)
                        s.IsActive = false;
                }

                model.IsActive = true;
                _context.Update(model);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!_context.ChurchSettings.Any(e => e.Id == model.Id))
                    return NotFound();
                throw;
            }

            return RedirectToAction(nameof(Index));
        }

    }
}






//using Microsoft.AspNetCore.Authorization;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.EntityFrameworkCore;
//using URC.Data;
//using URC.Models;

//namespace URC.Areas.Admin.Controllers
//{
//    [Area("Admin")]
//    [Authorize(Roles = "Admin,GroupLeader")]
//    public class ChurchSettingsController : Controller
//    {
//        private readonly ApplicationDbContext _context;

//        public ChurchSettingsController(ApplicationDbContext context)
//        {
//            _context = context;
//        }

//        // لیست تنظیمات
//        public async Task<IActionResult> Index()
//        {
//            var settings = await _context.ChurchSettings
//                .OrderByDescending(s => s.EffectiveDate)
//                .ToListAsync();
//            return View(settings);
//        }

//        // فرم ایجاد
//        public IActionResult Create() => View();

//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public async Task<IActionResult> Create(ChurchSettings setting)
//        {
//            if (!ModelState.IsValid)
//                return View(setting);

//            _context.Add(setting);
//            await _context.SaveChangesAsync();
//            return RedirectToAction(nameof(Index));
//        }

//        // ویرایش
//        public async Task<IActionResult> Edit(int id)
//        {
//            var setting = await _context.ChurchSettings.FindAsync(id);
//            if (setting == null) return NotFound();
//            return View(setting);
//        }

//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public async Task<IActionResult> Edit(int id, ChurchSettings setting)
//        {
//            if (id != setting.Id) return NotFound();

//            if (!ModelState.IsValid)
//                return View(setting);

//            _context.Update(setting);
//            await _context.SaveChangesAsync();
//            return RedirectToAction(nameof(Index));
//        }
//    }
//}



