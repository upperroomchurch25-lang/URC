using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using URC.Data;
using URC.Models;

namespace URC.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin,GroupLeader")]
    public class MembersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public MembersController(ApplicationDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        // 📋 لیست اعضا
        public async Task<IActionResult> Index()
        {
            var members = await _context.Members
                .OrderByDescending(m => m.JoinDate)
                .ToListAsync();

            return View(members);
        }

        // ➕ ایجاد عضو جدید
        public IActionResult Create() => View();// new Member());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Member member, IFormFile? PhotoFile)
        {
            if (!ModelState.IsValid)
                return View(member);
            if (PhotoFile != null && PhotoFile.Length > 0)
            {
                var folder = Path.Combine("wwwroot/images/events");
                if (!Directory.Exists(folder))
                    Directory.CreateDirectory(folder);

                var fileName = Guid.NewGuid() + Path.GetExtension(PhotoFile.FileName);
                var filePath = Path.Combine(folder, fileName);
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await PhotoFile.CopyToAsync(stream);
                }
                member.PhotoPath = "/images/members/" + fileName;
            }
            _context.Add(member);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));

          
        }

        // ✏️ ویرایش عضو
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var member = await _context.Members.FindAsync(id);
            if (member == null) return NotFound();
            return View(member);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Member member, IFormFile? PhotoFile)
        {
            if (id != member.Id) return NotFound();

            if (!ModelState.IsValid) return View(member);

            try
            {
                // دریافت نسخه‌ی قبلی برای مقایسه و حذف عکس قبلی در صورت نیاز
                var existingNews = await _context.Members.AsNoTracking().FirstOrDefaultAsync(n => n.Id == id);
                if (existingNews == null)
                    return NotFound();

                // اگر عکس جدید آپلود شده
                if (PhotoFile != null && PhotoFile.Length > 0)
                {
                    // حذف عکس قبلی (در صورت وجود)
                    if (!string.IsNullOrEmpty(existingNews.PhotoPath))
                    {
                        var oldPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", existingNews.PhotoPath.TrimStart('/'));
                        if (System.IO.File.Exists(oldPath))
                            System.IO.File.Delete(oldPath);
                    }

                    // ذخیره عکس جدید
                    var folder = Path.Combine("wwwroot", "images", "members");
                    if (!Directory.Exists(folder))
                        Directory.CreateDirectory(folder);

                    var fileName = Guid.NewGuid() + Path.GetExtension(PhotoFile.FileName);
                    var filePath = Path.Combine(folder, fileName);
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await PhotoFile.CopyToAsync(stream);
                    }

                    member.PhotoPath = "/images/members/" + fileName;
                }
                else
                {
                    // اگر عکس جدیدی انتخاب نشده، عکس قبلی حفظ شود
                    member.PhotoPath = existingNews.PhotoPath;
                }

                // ذخیره تغییرات
                _context.Update(member);
                await _context.SaveChangesAsync();

                TempData["Success"] = "✅ Member updated successfully!";
                return RedirectToAction(nameof(Index));
              
            }
            catch (DbUpdateException ex)
            {
                ModelState.AddModelError("", $"Error updating member: {ex.Message}");
                return View(member);
            }
        }

        // 🔍 جزئیات عضو
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var member = await _context.Members.FirstOrDefaultAsync(m => m.Id == id);
            if (member == null) return NotFound();
            return View(member);
        }

        // 🗑 حذف عضو
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var member = await _context.Members.FirstOrDefaultAsync(m => m.Id == id);
            if (member == null) return NotFound();
            return View(member);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var member = await _context.Members.FindAsync(id);
            if (member != null)
            {
                if (!string.IsNullOrEmpty(member.PhotoPath))
                {
                    string filePath = Path.Combine(_environment.WebRootPath, member.PhotoPath.TrimStart('/'));
                    if (System.IO.File.Exists(filePath))
                        System.IO.File.Delete(filePath);
                }

                _context.Members.Remove(member);
                await _context.SaveChangesAsync();

                TempData["Success"] = "✅ Member deleted successfully!";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}

