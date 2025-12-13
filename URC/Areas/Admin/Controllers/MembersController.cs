using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using URC.Data;
using URC.Models;
using Microsoft.AspNetCore.Hosting;
using System.IO;
using Microsoft.AspNetCore.Authorization;

namespace URC.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class MembersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;
        public MembersController(ApplicationDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        // GET: Members
        public async Task<IActionResult> Index()
        {
            return View(await _context.Members.ToListAsync());
        }

        // GET: Members/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var member = await _context.Members
                .FirstOrDefaultAsync(m => m.Id == id);
            if (member == null)
            {
                return NotFound();
            }

            return View(member);
        }
        [Authorize(Roles = "Admin,GroupLeader")]
        // GET: Members/Create
        public IActionResult Create()
        {
            return View();
        }
        [Authorize(Roles = "Admin,GroupLeader")]
        // POST: Members/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,FirstName,LastName,JoinDate,Email,Phone,PhotoPath,IsActive,Status")] Member member, IFormFile? PhotoPath)
        {
            if (ModelState.IsValid)
            {
                if (PhotoPath != null && PhotoPath.Length > 0)
                {
                    string uploadsFolder = Path.Combine(_environment.WebRootPath, "images/members");
                    Directory.CreateDirectory(uploadsFolder);

                    string uniqueFileName = Guid.NewGuid().ToString() + Path.GetExtension(PhotoPath.FileName);
                    string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await PhotoPath.CopyToAsync(fileStream);
                    }

                    member.PhotoPath = "/images/members/" + uniqueFileName;
                }

                _context.Add(member);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(member);

        }
        [Authorize(Roles = "Admin,GroupLeader")]
        // GET: Members/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var member = await _context.Members.FindAsync(id);
            if (member == null)
            {
                return NotFound();
            }
            return View(member);
        }
        [Authorize(Roles = "Admin,GroupLeader")]
        // POST: Members/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,FirstName,LastName,JoinDate,Email,Phone,PhotoPath,IsActive,Status")] Member member, IFormFile? Photo)
        {
            if (id != member.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                
                    try
                    {
                        // عضو فعلی از دیتابیس (برای دسترسی به عکس قدیمی)
                        var existingMember = await _context.Members.FindAsync(id);

                        if (existingMember == null)
                            return NotFound();

                        // اگر فایل جدیدی انتخاب شده
                        if (Photo != null && Photo.Length > 0)
                        {
                            string uploadsFolder = Path.Combine(_environment.WebRootPath, "Images/members");
                            Directory.CreateDirectory(uploadsFolder);

                            // حذف عکس قبلی (اگر وجود داشت)
                            if (!string.IsNullOrEmpty(existingMember.PhotoPath))
                            {
                                string oldPath = Path.Combine(_environment.WebRootPath, existingMember.PhotoPath.TrimStart('/'));
                                if (System.IO.File.Exists(oldPath))
                                    System.IO.File.Delete(oldPath);
                            }

                            // ذخیره عکس جدید
                            string uniqueFileName = Guid.NewGuid().ToString() + Path.GetExtension(Photo.FileName);
                            string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                            using (var stream = new FileStream(filePath, FileMode.Create))
                            {
                                await Photo.CopyToAsync(stream);
                            }

                            existingMember.PhotoPath = "/Images/members/" + uniqueFileName;
                        }

                        // بروزرسانی سایر فیلدها
                        existingMember.FirstName = member.FirstName;
                        existingMember.LastName = member.LastName;
                        existingMember.Email = member.Email;
                        existingMember.Phone = member.Phone;
                        existingMember.Status = member.Status;
                        existingMember.IsActive = member.IsActive;

                        await _context.SaveChangesAsync();
                        return RedirectToAction(nameof(Index));
                    }
                    catch (Exception)
                    {
                        ModelState.AddModelError("", "Error updating member");
                    }
                }
            return View(member);
        }
        [Authorize(Roles = "Admin,GroupLeader")]
        // GET: Members/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var member = await _context.Members
                .FirstOrDefaultAsync(m => m.Id == id);
            if (member == null)
            {
                return NotFound();
            }

            return View(member);
        }
        [Authorize(Roles = "Admin,GroupLeader")]
        // POST: Members/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var member = await _context.Members.FindAsync(id);
            if (member != null)
            {
                _context.Members.Remove(member);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool MemberExists(int id)
        {
            return _context.Members.Any(e => e.Id == id);
        }
    }
}
