using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using URC.Models;

namespace URC.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class UsersController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public UsersController(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
        {
            _userManager = userManager;
            _roleManager = roleManager;
        }

        // ------------------------
        // ✅ لیست کاربران
        // ------------------------
        public async Task<IActionResult> Index()
        {
            var users = await _userManager.Users.ToListAsync();
            return View(users);
        }

        // ------------------------
        // ✅ ویرایش اطلاعات شخصی
        // ------------------------
        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            if (id == null) return NotFound();
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();
            return View(user);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(ApplicationUser model)
        {
            var user = await _userManager.FindByIdAsync(model.Id);
            if (user == null) return NotFound();

            user.FirstName = model.FirstName;
            user.LastName = model.LastName;
            user.Email = model.Email;
            user.UserName = model.Email;
            user.Gender = model.Gender;
            user.Phone = model.Phone;
            user.Address = model.Address;
            user.IsActive = model.IsActive;

            await _userManager.UpdateAsync(user);
            return RedirectToAction(nameof(Index));
        }
        [HttpGet]
        public async Task<IActionResult> EditRoles(string id)
        {
            if (string.IsNullOrEmpty(id)) return NotFound();

            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            var roles = await _roleManager.Roles.ToListAsync();
            ViewBag.Roles = roles;
            return View(user);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> Create(ApplicationUser model, string password)
        {
            if (ModelState.IsValid)
            {
                var user = new ApplicationUser
                {
                    UserName = model.Email,
                    Email = model.Email,
                    FirstName = model.FirstName,
                    LastName = model.LastName,
                    Phone = model.Phone,
                    Gender= model.Gender,
                    Address = model.Address,
                    IsActive = true
                };

                var result = await _userManager.CreateAsync(user, password);
                if (result.Succeeded)
                {
                    return RedirectToAction(nameof(Index));
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }
            return View(model);
        }

        // ------------------------
        // ✅ صفحه‌ی مدیریت نقش‌ها برای یک کاربر
        // ------------------------
        [HttpGet]
        public async Task<IActionResult> ManageRoles(string id)
        {
            if (id == null) return NotFound();

            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            var roles = await _roleManager.Roles.ToListAsync();
            var userRoles = await _userManager.GetRolesAsync(user);

            var model = roles.Select(r => new UserRoleViewModel
            {
                RoleName = r.Name,
                IsAssigned = userRoles.Contains(r.Name)
            }).ToList();

            ViewBag.UserId = id;
            ViewBag.UserName = $"{user.FirstName} {user.LastName}";
            return View(model);
        }

        // ------------------------
        // ✅ متد AJAX برای آپدیت نقش‌ها (همون که گفتی)
        // ------------------------
        [HttpPost]
        public async Task<IActionResult> UpdateRole(string userId, string roleName, bool isAssigned)
        {
            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(roleName))
                return Json(new { success = false, message = "Invalid parameters" });

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return Json(new { success = false, message = "User not found" });

            if (isAssigned)
            {
                if (!await _userManager.IsInRoleAsync(user, roleName))
                    await _userManager.AddToRoleAsync(user, roleName);
                return Json(new { success = true, message = $"{roleName} assigned." });
            }
            else
            {
                if (await _userManager.IsInRoleAsync(user, roleName))
                    await _userManager.RemoveFromRoleAsync(user, roleName);
                return Json(new { success = true, message = $"{roleName} removed." });
            }
        }
    }
   
    // مدل کوچک مخصوص نمایش نقش‌ها
    public class UserRoleViewModel
    {
        public string RoleName { get; set; }
        public bool IsAssigned { get; set; }
    }
}


//using Microsoft.AspNetCore.Identity;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.EntityFrameworkCore;
//using URC.Data;
//using URC.Models;

//namespace URC.Areas.Admin.Controllers
//{
//    [Area("Admin")]
//    public class UsersController : Controller
//    {
//        private readonly UserManager<ApplicationUser> _userManager;
//        private readonly RoleManager<IdentityRole> _roleManager;

//        public UsersController(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
//        {
//            _userManager = userManager;
//            _roleManager = roleManager;
//        }


//            // لیست کاربران
//            public async Task<IActionResult> Index()
//            {
//                var users = await _userManager.Users.ToListAsync();
//                return View(users);
//            }

//            // صفحه ایجاد کاربر جدید
//            [HttpGet]
//            public IActionResult Create()
//            {
//                return View();
//            }

//            // ثبت کاربر جدید
//            [HttpPost]
//            public async Task<IActionResult> Create(ApplicationUser model, string password)
//            {
//                if (ModelState.IsValid)
//                {
//                    var user = new ApplicationUser
//                    {
//                        UserName = model.Email,
//                        Email = model.Email,
//                        FirstName = model.FirstName,
//                        LastName = model.LastName,
//                        Phone = model.Phone,
//                        Address = model.Address,
//                        IsActive = true
//                    };

//                    var result = await _userManager.CreateAsync(user, password);
//                    if (result.Succeeded)
//                    {
//                        return RedirectToAction(nameof(Index));
//                    }

//                    foreach (var error in result.Errors)
//                    {
//                        ModelState.AddModelError(string.Empty, error.Description);
//                    }
//                }
//                return View(model);
//            }

//            // ویرایش کاربر
//            [HttpGet]
//            public async Task<IActionResult> Edit(string id)
//            {
//                if (id == null) return NotFound();
//                var user = await _userManager.FindByIdAsync(id);
//                if (user == null) return NotFound();
//                return View(user);
//            }

//            [HttpPost]
//            public async Task<IActionResult> Edit(ApplicationUser model)
//            {
//                var user = await _userManager.FindByIdAsync(model.Id);
//                if (user == null) return NotFound();

//                user.FirstName = model.FirstName;
//                user.LastName = model.LastName;
//                user.Phone = model.Phone;
//                user.Address = model.Address;
//                user.Email = model.Email;
//                user.UserName = model.Email;
//                user.IsActive = model.IsActive;

//                await _userManager.UpdateAsync(user);
//                return RedirectToAction(nameof(Index));
//            }

//            // حذف کاربر
//            [HttpPost]
//            public async Task<IActionResult> Delete(string id)
//            {
//                var user = await _userManager.FindByIdAsync(id);
//                if (user != null)
//                {
//                    await _userManager.DeleteAsync(user);
//                }
//                return RedirectToAction(nameof(Index));
//            }


//        // GET: News/Edit/5
//        [HttpPost]
//        public async Task<IActionResult> UpdateRole(string userId, string roleName, bool isAssigned)
//        {
//            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(roleName))
//                return Json(new { success = false, message = "Invalid parameters" });

//            var user = await _userManager.FindByIdAsync(userId);
//            if (user == null)
//                return Json(new { success = false, message = "User not found" });

//            if (isAssigned)
//            {
//                if (!await _userManager.IsInRoleAsync(user, roleName))
//                    await _userManager.AddToRoleAsync(user, roleName);
//                return Json(new { success = true, message = $"{roleName} assigned." });
//            }
//            else
//            {
//                if (await _userManager.IsInRoleAsync(user, roleName))
//                    await _userManager.RemoveFromRoleAsync(user, roleName);
//                return Json(new { success = true, message = $"{roleName} removed." });
//            }
//        }


//    }
//}
