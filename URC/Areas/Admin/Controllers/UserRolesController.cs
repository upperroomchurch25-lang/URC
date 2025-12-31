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

        [ValidateAntiForgeryToken]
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

      
        [Authorize(Roles = "Admin,GroupLeader")]
        [HttpPost]
        [ValidateAntiForgeryToken]
       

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
        [ValidateAntiForgeryToken]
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



