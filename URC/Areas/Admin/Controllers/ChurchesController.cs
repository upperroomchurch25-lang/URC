using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using URC.Data;
using URC.Models;

namespace URC.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class ChurchesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ChurchesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // 📋 لیست کلیساها
        public async Task<IActionResult> Index()
        {
            var churches = await _context.Churches
                .OrderBy(c => c.Name)
                .ToListAsync();

            return View(churches);
        }

        // 🆕 فرم ایجاد کلیسا
        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Church model)
        {
            if (!ModelState.IsValid)
                return View(model);

            _context.Churches.Add(model);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Church created successfully.";
            return RedirectToAction(nameof(Index));
        }

        // ✏️ ویرایش کلیسا
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var church = await _context.Churches.FindAsync(id);
            if (church == null)
                return NotFound();

            return View(church);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Church model)
        {
            if (id != model.Id)
                return NotFound();

            if (!ModelState.IsValid)
                return View(model);

            var current = await _context.Churches.FindAsync(id);
            if (current == null)
                return NotFound();

            current.Name = model.Name;
            current.City = model.City;
            current.Address = model.Address;

            _context.Update(current);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Church updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        // 🗑 حذف کلیسا
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var church = await _context.Churches.FindAsync(id);
            if (church == null)
                return NotFound();

            return View(church);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var church = await _context.Churches.FindAsync(id);
            if (church != null)
            {
                _context.Churches.Remove(church);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Church deleted successfully.";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
