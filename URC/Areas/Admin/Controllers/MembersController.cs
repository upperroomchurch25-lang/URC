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

            //if (PhotoFile != null && PhotoFile.Length > 0)
            //{
            //    string uploadsFolder = Path.Combine("wwwroot/images/members");
            //    Directory.CreateDirectory(uploadsFolder);

            //    string uniqueFileName = Guid.NewGuid() + Path.GetExtension(PhotoFile.FileName); ;
            //    string filePath = Path.Combine(uploadsFolder, uniqueFileName);

            //    using (var fileStream = new FileStream(filePath, FileMode.Create))
            //        await PhotoFile.CopyToAsync(fileStream);

            //    member.PhotoPath = "/images/members/" + uniqueFileName;
            //}

            //_context.Members.Add(member);
            //await _context.SaveChangesAsync();

            //TempData["Success"] = "✅ Member added successfully!";
            //return RedirectToAction(nameof(Index));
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
                //var existing = await _context.Members.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);

                //if (PhotoFile != null && PhotoFile.Length > 0)
                //{
                //    string uploadsFolder = Path.Combine("wwwroot/images/members");
                //    Directory.CreateDirectory(uploadsFolder);

                //    string uniqueFileName = Guid.NewGuid().ToString() + Path.GetExtension(PhotoFile.FileName);
                //    string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                //    using (var fileStream = new FileStream(filePath, FileMode.Create))
                //        await PhotoFile.CopyToAsync(fileStream);

                //    // حذف عکس قبلی
                //    if (!string.IsNullOrEmpty(existing?.PhotoPath))
                //    {
                //        string oldPath = Path.Combine(_environment.WebRootPath, existing.PhotoPath.TrimStart('/'));
                //        if (System.IO.File.Exists(oldPath))
                //            System.IO.File.Delete(oldPath);
                //    }

                //    member.PhotoPath = "/images/members/" + uniqueFileName;
                //}
                //else
                //{
                //    member.PhotoPath = existing?.PhotoPath;
                //}

                //_context.Update(member);
                //await _context.SaveChangesAsync();

                //TempData["Success"] = "✅ Member updated successfully!";
                //return RedirectToAction(nameof(Index));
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


//using System;
//using System.Collections.Generic;
//using System.Linq;
//using System.Threading.Tasks;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.AspNetCore.Mvc.Rendering;
//using Microsoft.EntityFrameworkCore;
//using URC.Data;
//using URC.Models;
//using Microsoft.AspNetCore.Hosting;
//using System.IO;
//using Microsoft.AspNetCore.Authorization;

//namespace URC.Areas.Admin.Controllers
//{
//    [Area("Admin")]
//    [Authorize(Roles = "Admin")]
//    public class MembersController : Controller
//    {
//        private readonly ApplicationDbContext _context;
//        private readonly IWebHostEnvironment _environment;
//        public MembersController(ApplicationDbContext context, IWebHostEnvironment environment)
//        {
//            _context = context;
//            _environment = environment;
//        }

//        // GET: Members
//        public async Task<IActionResult> Index()
//        {
//            return View(await _context.Members.ToListAsync());
//        }

//        // GET: Members/Details/5
//        public async Task<IActionResult> Details(int? id)
//        {
//            if (id == null)
//            {
//                return NotFound();
//            }

//            var member = await _context.Members
//                .FirstOrDefaultAsync(m => m.Id == id);
//            if (member == null)
//            {
//                return NotFound();
//            }

//            return View(member);
//        }
//        [Authorize(Roles = "Admin,GroupLeader")]
//        // GET: Members/Create
//        public IActionResult Create()
//        {
//            return View();
//        }
//        [Authorize(Roles = "Admin,GroupLeader")]
//        // POST: Members/Create
//        // To protect from overposting attacks, enable the specific properties you want to bind to.
//        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public async Task<IActionResult> Create([Bind("Id,FirstName,LastName,JoinDate,Email,Phone,PhotoPath,IsActive,Status")] Member member, IFormFile? PhotoPath)
//        {
//            if (ModelState.IsValid)
//            {
//                if (PhotoPath != null && PhotoPath.Length > 0)
//                {
//                    string uploadsFolder = Path.Combine(_environment.WebRootPath, "images/members");
//                    Directory.CreateDirectory(uploadsFolder);

//                    string uniqueFileName = Guid.NewGuid().ToString() + Path.GetExtension(PhotoPath.FileName);
//                    string filePath = Path.Combine(uploadsFolder, uniqueFileName);

//                    using (var fileStream = new FileStream(filePath, FileMode.Create))
//                    {
//                        await PhotoPath.CopyToAsync(fileStream);
//                    }

//                    member.PhotoPath = "/images/members/" + uniqueFileName;
//                }

//                _context.Add(member);
//                await _context.SaveChangesAsync();
//                return RedirectToAction(nameof(Index));
//            }
//            return View(member);

//        }
//        [Authorize(Roles = "Admin,GroupLeader")]
//        // GET: Members/Edit/5
//        public async Task<IActionResult> Edit(int? id)
//        {
//            if (id == null)
//            {
//                return NotFound();
//            }

//            var member = await _context.Members.FindAsync(id);
//            if (member == null)
//            {
//                return NotFound();
//            }
//            return View(member);
//        }
//        [Authorize(Roles = "Admin,GroupLeader")]
//        // POST: Members/Edit/5
//        // To protect from overposting attacks, enable the specific properties you want to bind to.
//        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public async Task<IActionResult> Edit(int id, [Bind("Id,FirstName,LastName,JoinDate,Email,Phone,PhotoPath,IsActive,Status")] Member member, IFormFile? Photo)
//        {
//            if (id != member.Id)
//            {
//                return NotFound();
//            }

//            if (ModelState.IsValid)
//            {

//                    try
//                    {
//                        // عضو فعلی از دیتابیس (برای دسترسی به عکس قدیمی)
//                        var existingMember = await _context.Members.FindAsync(id);

//                        if (existingMember == null)
//                            return NotFound();

//                        // اگر فایل جدیدی انتخاب شده
//                        if (Photo != null && Photo.Length > 0)
//                        {
//                            string uploadsFolder = Path.Combine(_environment.WebRootPath, "Images/members");
//                            Directory.CreateDirectory(uploadsFolder);

//                            // حذف عکس قبلی (اگر وجود داشت)
//                            if (!string.IsNullOrEmpty(existingMember.PhotoPath))
//                            {
//                                string oldPath = Path.Combine(_environment.WebRootPath, existingMember.PhotoPath.TrimStart('/'));
//                                if (System.IO.File.Exists(oldPath))
//                                    System.IO.File.Delete(oldPath);
//                            }

//                            // ذخیره عکس جدید
//                            string uniqueFileName = Guid.NewGuid().ToString() + Path.GetExtension(Photo.FileName);
//                            string filePath = Path.Combine(uploadsFolder, uniqueFileName);

//                            using (var stream = new FileStream(filePath, FileMode.Create))
//                            {
//                                await Photo.CopyToAsync(stream);
//                            }

//                            existingMember.PhotoPath = "/Images/members/" + uniqueFileName;
//                        }

//                        // بروزرسانی سایر فیلدها
//                        existingMember.FirstName = member.FirstName;
//                        existingMember.LastName = member.LastName;
//                        existingMember.Email = member.Email;
//                        existingMember.Phone = member.Phone;
//                        existingMember.Status = member.Status;
//                        existingMember.IsActive = member.IsActive;

//                        await _context.SaveChangesAsync();
//                        return RedirectToAction(nameof(Index));
//                    }
//                    catch (Exception)
//                    {
//                        ModelState.AddModelError("", "Error updating member");
//                    }
//                }
//            return View(member);
//        }
//        [Authorize(Roles = "Admin,GroupLeader")]
//        // GET: Members/Delete/5
//        public async Task<IActionResult> Delete(int? id)
//        {
//            if (id == null)
//            {
//                return NotFound();
//            }

//            var member = await _context.Members
//                .FirstOrDefaultAsync(m => m.Id == id);
//            if (member == null)
//            {
//                return NotFound();
//            }

//            return View(member);
//        }
//        [Authorize(Roles = "Admin,GroupLeader")]
//        // POST: Members/Delete/5
//        [HttpPost, ActionName("Delete")]
//        [ValidateAntiForgeryToken]
//        public async Task<IActionResult> DeleteConfirmed(int id)
//        {
//            var member = await _context.Members.FindAsync(id);
//            if (member != null)
//            {
//                _context.Members.Remove(member);
//            }

//            await _context.SaveChangesAsync();
//            return RedirectToAction(nameof(Index));
//        }

//        private bool MemberExists(int id)
//        {
//            return _context.Members.Any(e => e.Id == id);
//        }
//    }
//}
