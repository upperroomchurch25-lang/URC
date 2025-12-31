using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using URC.Data;
using URC.Models;

namespace URC.Controllers
{
    [Authorize]
    public class UserAvailabilitiesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public UserAvailabilitiesController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            var userAvailabilities = await _context.UserAvailabilities
                .Where(a => a.UserId == user.Id)
                .OrderByDescending(a => a.StartDate)
                .ToListAsync();
            return View(userAvailabilities);
        }

        public IActionResult Create() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(UserAvailability userAvailabilitie)
        {
            var user = await _userManager.GetUserAsync(User);
            userAvailabilitie.UserId = user.Id;

            if (ModelState.IsValid)
            {
                _context.UserAvailabilities.Add(userAvailabilitie);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(userAvailabilitie);
        }
    }
}
