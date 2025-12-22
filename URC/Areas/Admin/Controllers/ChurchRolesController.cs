using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using URC.Data;
using URC.Models;

namespace URC.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin,GroupLeader")]
    public class ChurchRolesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ChurchRolesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // 📋 نمایش همه نقش‌ها
        public async Task<IActionResult> Index()
        {
            var roles = await _context.ChurchRoles
                .OrderBy(r => r.NameEn)
                .ToListAsync();

            return View(roles);
        }

        // ➕ ایجاد نقش جدید
        public IActionResult Create()
        {
            return View(new ChurchRole());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ChurchRole role)
        {
            if (!ModelState.IsValid)
                return View(role);

            try
            {
                _context.ChurchRoles.Add(role);
                await _context.SaveChangesAsync();

                TempData["Success"] = "✅ Role created successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"❌ Error creating role: {ex.Message}");
                return View(role);
            }
        }

        // ✏️ ویرایش نقش
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var role = await _context.ChurchRoles.FindAsync(id);
            if (role == null)
                return NotFound();

            return View(role);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ChurchRole role)
        {
            if (id != role.Id)
                return NotFound();

            if (!ModelState.IsValid)
                return View(role);

            try
            {
                _context.Update(role);
                await _context.SaveChangesAsync();

                TempData["Success"] = "✅ Role updated successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException ex)
            {
                ModelState.AddModelError("", $"❌ Error updating role: {ex.Message}");
                return View(role);
            }
        }

        // 🔍 جزئیات نقش (اختیاری)
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var role = await _context.ChurchRoles
                .FirstOrDefaultAsync(r => r.Id == id);

            if (role == null)
                return NotFound();

            return View(role);
        }

        // 🗑 حذف نقش
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var role = await _context.ChurchRoles
                .FirstOrDefaultAsync(m => m.Id == id);

            if (role == null)
                return NotFound();

            return View(role);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var role = await _context.ChurchRoles
                .Include(r => r.UserRoles)
                .Include(r => r.UserChurchRoles)
                .Include(r => r.MemberRoles)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (role == null)
                return NotFound();

            // جلوگیری از حذف نقش‌هایی که در حال استفاده‌اند
            if ((role.UserRoles?.Any() ?? false) ||
                (role.UserChurchRoles?.Any() ?? false) ||
                (role.MemberRoles?.Any() ?? false))
            {
                TempData["Error"] = "⚠️ This role is currently assigned to users or members and cannot be deleted.";
                return RedirectToAction(nameof(Index));
            }

            _context.ChurchRoles.Remove(role);
            await _context.SaveChangesAsync();

            TempData["Success"] = "✅ Role deleted successfully.";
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
//    public class ChurchRolesController : Controller
//    {
//        private readonly ApplicationDbContext _context;

//        public ChurchRolesController(ApplicationDbContext context)
//        {
//            _context = context;
//        }

//        // GET: Admin/ChurchRoles
//        public async Task<IActionResult> Index()
//        {
//            var roles = await _context.ChurchRoles.ToListAsync();
//            return View(roles);
//        }

//        // GET: Admin/ChurchRoles/Create
//        public IActionResult Create()
//        {
//            return View();
//        }

//        // POST: Admin/ChurchRoles/Create
//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public async Task<IActionResult> Create(ChurchRole role)
//        {
//            if (ModelState.IsValid)
//            {
//                _context.Add(role);
//                await _context.SaveChangesAsync();
//                TempData["Success"] = "Role added successfully!";
//                return RedirectToAction(nameof(Index));
//            }
//            return View(role);
//        }

//        // GET: Admin/ChurchRoles/Edit/5
//        public async Task<IActionResult> Edit(int? id)
//        {
//            if (id == null) return NotFound();
//            var role = await _context.ChurchRoles.FindAsync(id);
//            if (role == null) return NotFound();
//            return View(role);
//        }

//        // POST: Admin/ChurchRoles/Edit/5
//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public async Task<IActionResult> Edit(int id, ChurchRole role)
//        {
//            if (id != role.Id) return NotFound();
//            if (ModelState.IsValid)
//            {
//                try
//                {
//                    _context.Update(role);
//                    await _context.SaveChangesAsync();
//                    TempData["Success"] = "Role updated successfully!";
//                    return RedirectToAction(nameof(Index));
//                }
//                catch (DbUpdateException ex)
//                {
//                    ModelState.AddModelError("", $"Error updating role: {ex.Message}");
//                }
//            }
//            return View(role);
//        }

//        // GET: Admin/ChurchRoles/Delete/5
//        public async Task<IActionResult> Delete(int? id)
//        {
//            if (id == null) return NotFound();
//            var role = await _context.ChurchRoles.FirstOrDefaultAsync(m => m.Id == id);
//            if (role == null) return NotFound();

//            return View(role);
//        }

//        // POST: Admin/ChurchRoles/Delete/5
//        [HttpPost, ActionName("Delete")]
//        [ValidateAntiForgeryToken]
//        public async Task<IActionResult> DeleteConfirmed(int id)
//        {
//            var role = await _context.ChurchRoles.FindAsync(id);
//            if (role != null)
//            {
//                _context.ChurchRoles.Remove(role);
//                await _context.SaveChangesAsync();
//                TempData["Success"] = "Role deleted successfully!";
//            }
//            return RedirectToAction(nameof(Index));
//        }
//    }
//}



