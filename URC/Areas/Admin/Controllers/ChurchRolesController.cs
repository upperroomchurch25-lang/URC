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

        // GET: Admin/ChurchRoles
        public async Task<IActionResult> Index()
        {
            var roles = await _context.ChurchRoles.ToListAsync();
            return View(roles);
        }

        // GET: Admin/ChurchRoles/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Admin/ChurchRoles/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ChurchRole role)
        {
            if (ModelState.IsValid)
            {
                _context.Add(role);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Role added successfully!";
                return RedirectToAction(nameof(Index));
            }
            return View(role);
        }

        // GET: Admin/ChurchRoles/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var role = await _context.ChurchRoles.FindAsync(id);
            if (role == null) return NotFound();
            return View(role);
        }

        // POST: Admin/ChurchRoles/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ChurchRole role)
        {
            if (id != role.Id) return NotFound();
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(role);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Role updated successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateException ex)
                {
                    ModelState.AddModelError("", $"Error updating role: {ex.Message}");
                }
            }
            return View(role);
        }

        // GET: Admin/ChurchRoles/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var role = await _context.ChurchRoles.FirstOrDefaultAsync(m => m.Id == id);
            if (role == null) return NotFound();

            return View(role);
        }

        // POST: Admin/ChurchRoles/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var role = await _context.ChurchRoles.FindAsync(id);
            if (role != null)
            {
                _context.ChurchRoles.Remove(role);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Role deleted successfully!";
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

//namespace URC.Areas.Admin.Controllers
//{
//    [Area("Admin")]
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
//            return View(await _context.ChurchRoles.ToListAsync());
//        }

//        // GET: Admin/ChurchRoles/Details/5
//        public async Task<IActionResult> Details(int? id)
//        {
//            if (id == null)
//            {
//                return NotFound();
//            }

//            var churchRole = await _context.ChurchRoles
//                .FirstOrDefaultAsync(m => m.Id == id);
//            if (churchRole == null)
//            {
//                return NotFound();
//            }

//            return View(churchRole);
//        }

//        // GET: Admin/ChurchRoles/Create
//        public IActionResult Create()
//        {
//            return View();
//        }

//        // POST: Admin/ChurchRoles/Create
//        // To protect from overposting attacks, enable the specific properties you want to bind to.
//        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public async Task<IActionResult> Create([Bind("Id,NameEn,NameFa,RequiredCountPerService")] ChurchRole churchRole)
//        {
//            if (ModelState.IsValid)
//            {
//                _context.Add(churchRole);
//                await _context.SaveChangesAsync();
//                return RedirectToAction(nameof(Index));
//            }
//            return View(churchRole);
//        }

//        // GET: Admin/ChurchRoles/Edit/5
//        public async Task<IActionResult> Edit(int? id)
//        {
//            if (id == null)
//            {
//                return NotFound();
//            }

//            var churchRole = await _context.ChurchRoles.FindAsync(id);
//            if (churchRole == null)
//            {
//                return NotFound();
//            }
//            return View(churchRole);
//        }

//        // POST: Admin/ChurchRoles/Edit/5
//        // To protect from overposting attacks, enable the specific properties you want to bind to.
//        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public async Task<IActionResult> Edit(int id, [Bind("Id,NameEn,NameFa,RequiredCountPerService")] ChurchRole churchRole)
//        {
//            if (id != churchRole.Id)
//            {
//                return NotFound();
//            }

//            if (ModelState.IsValid)
//            {
//                try
//                {
//                    _context.Update(churchRole);
//                    await _context.SaveChangesAsync();
//                }
//                catch (DbUpdateConcurrencyException)
//                {
//                    if (!ChurchRoleExists(churchRole.Id))
//                    {
//                        return NotFound();
//                    }
//                    else
//                    {
//                        throw;
//                    }
//                }
//                return RedirectToAction(nameof(Index));
//            }
//            return View(churchRole);
//        }

//        // GET: Admin/ChurchRoles/Delete/5
//        public async Task<IActionResult> Delete(int? id)
//        {
//            if (id == null)
//            {
//                return NotFound();
//            }

//            var churchRole = await _context.ChurchRoles
//                .FirstOrDefaultAsync(m => m.Id == id);
//            if (churchRole == null)
//            {
//                return NotFound();
//            }

//            return View(churchRole);
//        }

//        // POST: Admin/ChurchRoles/Delete/5
//        [HttpPost, ActionName("Delete")]
//        [ValidateAntiForgeryToken]
//        public async Task<IActionResult> DeleteConfirmed(int id)
//        {
//            var churchRole = await _context.ChurchRoles.FindAsync(id);
//            if (churchRole != null)
//            {
//                _context.ChurchRoles.Remove(churchRole);
//            }

//            await _context.SaveChangesAsync();
//            return RedirectToAction(nameof(Index));
//        }

//        private bool ChurchRoleExists(int id)
//        {
//            return _context.ChurchRoles.Any(e => e.Id == id);
//        }
//    }
//}
