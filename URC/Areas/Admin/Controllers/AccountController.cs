using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using URC.Data;
using URC.Models;

namespace URC.Areas.Admin.Controllers
{
    [Area("Admin")]
   // [Authorize(Roles = "Admin")]
    [Authorize]
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;

        public AccountController(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        // ✅ نمایش فرم تغییر رمز
        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View();
        }

        // ✅ پردازش فرم تغییر رمز
        [HttpPost]
        public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            if (string.IsNullOrWhiteSpace(oldPassword) || string.IsNullOrWhiteSpace(newPassword))
            {
                ViewBag.Error = "لطفاً تمام فیلدها را پر کنید.";
                return View();
            }

            if (newPassword != confirmPassword)
            {
                ViewBag.Error = "رمز جدید و تکرار آن مطابقت ندارند.";
                return View();
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                ViewBag.Error = "کاربر یافت نشد.";
                return View();
            }

            var result = await _userManager.ChangePasswordAsync(user, oldPassword, newPassword);

            if (result.Succeeded)
            {
                await _signInManager.RefreshSignInAsync(user);
                ViewBag.Success = "رمز عبور با موفقیت تغییر یافت ✅";
            }
            else
            {
                ViewBag.Error = string.Join("<br/>", result.Errors.Select(e => e.Description));
            }

            return View();
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home", new { area = "" });
        }

    }
}

