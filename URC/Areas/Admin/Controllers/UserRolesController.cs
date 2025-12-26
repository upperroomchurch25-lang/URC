using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using URC.Data;
using URC.Models;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using URC.Data;
using URC.Models;
using Microsoft.AspNetCore.Authorization;

namespace URC.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class UserRolesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public UserRolesController(ApplicationDbContext context)
        {
            _context = context;
        }
        [Authorize(Roles = "Admin,GroupLeader")]
        // GET: Admin/UserRoles
        public async Task<IActionResult> Index()
        {
            var users = await _context.Users.ToListAsync();
            var roles = await _context.ChurchRoles.Where(r => r.IsActive).ToListAsync();

            ViewBag.Users = users;
            ViewBag.Roles = roles;

            var userRoles = await _context.UserRoles
                .Include(u => u.User)
                .Include(u => u.Role)
                .ToListAsync();

            return View(userRoles);
        }
        [Authorize(Roles = "Admin,GroupLeader")]
        [HttpPost]

  
        public async Task<IActionResult> AssignRole(string userId, int roleId, double weight = 1.0)
        {
            var exists = await _context.UserRoles.FirstOrDefaultAsync(x => x.UserId == userId && x.RoleId == roleId);
            if (exists != null)
                return Json(new { success = false, message = "User already has this role." });

            var newRole = new UserRole { UserId = userId, RoleId = roleId, Weight = weight };
            _context.UserRoles.Add(newRole);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Role assigned successfully ✅" });
        }

        //public async Task<IActionResult> AssignRole(string userId, int roleId)
        //{
        //    if (string.IsNullOrEmpty(userId) || roleId == 0)
        //        return Json(new { success = false, message = "Invalid data" });

        //    var exists = await _context.UserRoles
        //        .AnyAsync(ur => ur.UserId == userId && ur.RoleId == roleId);
        //    if (exists)
        //        return Json(new { success = false, message = "Role already assigned" });

        //    var newRole = new UserRole
        //    {
        //        UserId = userId,
        //        RoleId = roleId
        //    };

        //    _context.UserRoles.Add(newRole);
        //    await _context.SaveChangesAsync();
        //    return Json(new { success = true, message = "Role assigned successfully" });
        //}
        [Authorize(Roles = "Admin,GroupLeader")]
        [HttpPost]
        //public async Task<IActionResult> RemoveRole(int id)
        //{
        //    var ur = await _context.UserRoles.FindAsync(id);
        //    if (ur == null)
        //        return Json(new { success = false });

        //    _context.UserRoles.Remove(ur);
        //    await _context.SaveChangesAsync();
        //    return Json(new { success = true });
        //}



       

        
        public async Task<IActionResult> RemoveRole(string userId, int roleId)
        {
            var ur = await _context.UserRoles.FirstOrDefaultAsync(x => x.UserId == userId && x.RoleId == roleId);
            if (ur == null)
                return Json(new { success = false, message = "Not found." });

            _context.UserRoles.Remove(ur);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Removed successfully ✅" });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateWeight(string userId, int roleId, double weight)
        {
            var ur = await _context.UserRoles.FirstOrDefaultAsync(x => x.UserId == userId && x.RoleId == roleId);
            if (ur == null)
                return Json(new { success = false, message = "Role not found." });

            ur.Weight = weight;
            _context.UserRoles.Update(ur);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Weight updated successfully ✅" });
        }



    }
}

// GET: Admin/UserRoles
// ✅ نمایش کاربران با نقش‌های فعلی
//public async Task<IActionResult> Index()
//{
//    var users = await _context.Users
//        .Include(u => u.UserRoles)
//        .ThenInclude(ur => ur.Role)
//        .ToListAsync();

//    return View(users);
//}
//// GET: Admin/UserRoles/Details/5
//public async Task<IActionResult> Details(string id)
//{
//    if (id == null)
//    {
//        return NotFound();
//    }

//    var userRole = await _context.UserRoles
//        .Include(u => u.Role)
//        .Include(u => u.User)
//        .FirstOrDefaultAsync(m => m.UserId == id);
//    if (userRole == null)
//    {
//        return NotFound();
//    }

//    return View(userRole);
//}

//// ✅ نمایش فرم تخصیص نقش
//public IActionResult Assign()
//{
//    // کاربران
//    var users = _context.Users
//        .Select(u => new { u.Id, u.UserName })
//        .ToList();
//    ViewBag.Users = users;

//    // نقش‌ها
//    ViewBag.Roles = _context.ChurchRoles.ToList();

//    return View();
//}


//// ✅ ذخیره تخصیص نقش
//[HttpPost]
//[ValidateAntiForgeryToken]
//public async Task<IActionResult> Assign(string userId, List<int> selectedRoles)
//{
//    if (string.IsNullOrEmpty(userId) || selectedRoles == null || selectedRoles.Count == 0)
//    {
//        TempData["Error"] = "Please select a user and at least one role.";
//        return RedirectToAction(nameof(Assign));
//    }

//    foreach (var roleId in selectedRoles)
//    {
//        bool exists = _context.UserRoles.Any(ur => ur.UserId == userId && ur.RoleId == roleId);
//        if (!exists)
//        {
//            _context.UserRoles.Add(new UserRole { UserId = userId, RoleId = roleId });
//        }
//    }

//    await _context.SaveChangesAsync();
//    TempData["Success"] = "Roles assigned successfully.";
//    return RedirectToAction(nameof(Index));
//}

//// ✅ حذف نقش از کاربر
//public async Task<IActionResult> RemoveRole(string userId, int roleId)
//{
//    var userRole = await _context.UserRoles
//        .FirstOrDefaultAsync(ur => ur.UserId == userId && ur.RoleId == roleId);

//    if (userRole != null)
//    {
//        _context.UserRoles.Remove(userRole);
//        await _context.SaveChangesAsync();
//        TempData["Success"] = "Role removed.";
//    }

//    return RedirectToAction(nameof(Index));
//}
//// GET: Admin/UserRoles/Create
//public IActionResult Create()
//{
//    ViewData["RoleId"] = new SelectList(_context.ChurchRoles, "Id", "NameEn");
//    ViewData["UserId"] = new SelectList(_context.Set<ApplicationUser>(), "Id", "Id");
//    return View();
//}

//// POST: Admin/UserRoles/Create
//// To protect from overposting attacks, enable the specific properties you want to bind to.
//// For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
//[HttpPost]
//[ValidateAntiForgeryToken]
//public async Task<IActionResult> Create([Bind("UserId,RoleId")] UserRole userRole)
//{
//    if (ModelState.IsValid)
//    {
//        _context.Add(userRole);
//        await _context.SaveChangesAsync();
//        return RedirectToAction(nameof(Index));
//    }
//    ViewData["RoleId"] = new SelectList(_context.ChurchRoles, "Id", "NameEn", userRole.RoleId);
//    ViewData["UserId"] = new SelectList(_context.Set<ApplicationUser>(), "Id", "Id", userRole.UserId);
//    return View(userRole);
//}

//// GET: Admin/UserRoles/Edit/5
//public async Task<IActionResult> Edit(string id)
//{
//    if (id == null)
//    {
//        return NotFound();
//    }

//    var userRole = await _context.UserRoles.FindAsync(id);
//    if (userRole == null)
//    {
//        return NotFound();
//    }
//    ViewData["RoleId"] = new SelectList(_context.ChurchRoles, "Id", "NameEn", userRole.RoleId);
//    ViewData["UserId"] = new SelectList(_context.Set<ApplicationUser>(), "Id", "Id", userRole.UserId);
//    return View(userRole);
//}

//// POST: Admin/UserRoles/Edit/5
//// To protect from overposting attacks, enable the specific properties you want to bind to.
//// For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
//[HttpPost]
//[ValidateAntiForgeryToken]
//public async Task<IActionResult> Edit(string id, [Bind("UserId,RoleId")] UserRole userRole)
//{
//    if (id != userRole.UserId)
//    {
//        return NotFound();
//    }

//    if (ModelState.IsValid)
//    {
//        try
//        {
//            _context.Update(userRole);
//            await _context.SaveChangesAsync();
//        }
//        catch (DbUpdateConcurrencyException)
//        {
//            if (!UserRoleExists(userRole.UserId))
//            {
//                return NotFound();
//            }
//            else
//            {
//                throw;
//            }
//        }
//        return RedirectToAction(nameof(Index));
//    }
//    ViewData["RoleId"] = new SelectList(_context.ChurchRoles, "Id", "NameEn", userRole.RoleId);
//    ViewData["UserId"] = new SelectList(_context.Set<ApplicationUser>(), "Id", "Id", userRole.UserId);
//    return View(userRole);
//}

//// GET: Admin/UserRoles/Delete/5
//public async Task<IActionResult> Delete(string id)
//{
//    if (id == null)
//    {
//        return NotFound();
//    }

//    var userRole = await _context.UserRoles
//        .Include(u => u.Role)
//        .Include(u => u.User)
//        .FirstOrDefaultAsync(m => m.UserId == id);
//    if (userRole == null)
//    {
//        return NotFound();
//    }

//    return View(userRole);
//}

//// POST: Admin/UserRoles/Delete/5
//[HttpPost, ActionName("Delete")]
//[ValidateAntiForgeryToken]
//public async Task<IActionResult> DeleteConfirmed(string id)
//{
//    var userRole = await _context.UserRoles.FindAsync(id);
//    if (userRole != null)
//    {
//        _context.UserRoles.Remove(userRole);
//    }

//    await _context.SaveChangesAsync();
//    return RedirectToAction(nameof(Index));
//}


