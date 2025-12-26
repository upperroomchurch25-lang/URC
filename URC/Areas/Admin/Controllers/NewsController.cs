using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using URC.Data;
using URC.Models;

namespace URC.Areas.Admin.Controllers
{
    [Area("Admin")]
    //[Authorize(Roles = "Admin")]
    public class NewsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public NewsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: News
        public async Task<IActionResult> Index()
        {
            return View(await _context.News.ToListAsync());
        }

        // GET: News/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var news = await _context.News
                .FirstOrDefaultAsync(m => m.Id == id);
            if (news == null)
            {
                return NotFound();
            }

            return View(news);
        }
        [Authorize(Roles = "Admin,GroupLeader")]
        // GET: News/Create
        public IActionResult Create()
        {
            //ViewData["Title"] = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "fa" ? "ایجاد خبر" : "Create News";
            return View();//new News());
        }
        [Authorize(Roles = "Admin,GroupLeader")]
        // POST: News/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]

        [HttpPost]
        public async Task<IActionResult> Create(News news, IFormFile mainImageFile, List<IFormFile> galleryFiles)
        {
            if (ModelState.IsValid)
            {
                // ذخیره عکس اصلی
                if (mainImageFile != null && mainImageFile.Length > 0)
                {
                    var folder = Path.Combine("wwwroot/images/news");
                    Directory.CreateDirectory(folder);

                    var fileName = Guid.NewGuid() + Path.GetExtension(mainImageFile.FileName);
                    var filePath = Path.Combine(folder, fileName);
                    using (var stream = new FileStream(filePath, FileMode.Create))
                        await mainImageFile.CopyToAsync(stream);

                    news.MainImagePath = "/images/news/" + fileName;
                }

                // ذخیره گالری
                var galleryPaths = new List<string>();
                if (galleryFiles != null && galleryFiles.Count > 0)
                {
                    var folder = Path.Combine("wwwroot/images/news/gallery");
                    Directory.CreateDirectory(folder);

                    foreach (var file in galleryFiles)
                    {
                        if (file.Length > 0)
                        {
                            var fileName = Guid.NewGuid() + Path.GetExtension(file.FileName);
                            var filePath = Path.Combine(folder, fileName);
                            using (var stream = new FileStream(filePath, FileMode.Create))
                                await file.CopyToAsync(stream);
                            galleryPaths.Add("/images/news/gallery/" + fileName);
                        }
                    }
                }

                news.GalleryImages = galleryPaths;

                _context.Add(news);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }
            return View(news);
        }

        //public async Task<IActionResult> Create([Bind("Id,Title,TitleFa,Content,ContentFa,ImagePath,PublishDate")] News news, IFormFile imageFile)
        //{
        //    if (ModelState.IsValid)
        //    {
        //        if (imageFile != null && imageFile.Length > 0)
        //        {
        //            var folder = Path.Combine("wwwroot/images/news");
        //            if (!Directory.Exists(folder))
        //                Directory.CreateDirectory(folder);

        //            var fileName = Guid.NewGuid() + Path.GetExtension(imageFile.FileName);
        //            var filePath = Path.Combine(folder, fileName);
        //            using (var stream = new FileStream(filePath, FileMode.Create))
        //            {
        //                await imageFile.CopyToAsync(stream);
        //            }
        //            news.ImagePath = "/images/news/" + fileName;
        //        }
        //        _context.Add(news);
        //        await _context.SaveChangesAsync();
        //        return RedirectToAction(nameof(Index));
        //    }
        //    return View(news);
        //}
        [Authorize(Roles = "Admin,GroupLeader")]
        // GET: News/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var news = await _context.News.FindAsync(id);
            if (news == null)
            {
                return NotFound();
            }
            return View(news);
        }
        [Authorize(Roles = "Admin,GroupLeader")]
        // POST: News/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.

        [HttpPost]
        [ValidateAntiForgeryToken]
    
        public async Task<IActionResult> Edit(int id, News news, IFormFile mainImageFile, List<IFormFile> galleryFiles, List<string>? keepGalleryImages)
        {
            if (id != news.Id)
                return NotFound();

            var existingNews = await _context.News.FindAsync(id);
            if (existingNews == null)
                return NotFound();

            if (ModelState.IsValid)
            {
                // 🔹 حذف عکس اصلی قبلی اگر عکس جدید انتخاب شد
                if (mainImageFile != null && mainImageFile.Length > 0)
                {
                    if (!string.IsNullOrEmpty(existingNews.MainImagePath))
                    {
                        var oldPath = Path.Combine("wwwroot", existingNews.MainImagePath.TrimStart('/'));
                        if (System.IO.File.Exists(oldPath))
                            System.IO.File.Delete(oldPath);
                    }

                    var folder = Path.Combine("wwwroot/images/news");
                    Directory.CreateDirectory(folder);

                    var fileName = Guid.NewGuid() + Path.GetExtension(mainImageFile.FileName);
                    var filePath = Path.Combine(folder, fileName);
                    using (var stream = new FileStream(filePath, FileMode.Create))
                        await mainImageFile.CopyToAsync(stream);

                    existingNews.MainImagePath = "/images/news/" + fileName;
                }

                // 🔹 به‌روزرسانی عکس‌های گالری
                var galleryList = keepGalleryImages ?? new List<string>();

                if (galleryFiles != null && galleryFiles.Any())
                {
                    var folder = Path.Combine("wwwroot/images/news/gallery");
                    Directory.CreateDirectory(folder);

                    foreach (var file in galleryFiles)
                    {
                        var fileName = Guid.NewGuid() + Path.GetExtension(file.FileName);
                        var filePath = Path.Combine(folder, fileName);
                        using (var stream = new FileStream(filePath, FileMode.Create))
                            await file.CopyToAsync(stream);

                        galleryList.Add("/images/news/gallery/" + fileName);
                    }
                }

                existingNews.Title = news.Title;
                existingNews.TitleFa = news.TitleFa;
                existingNews.Content = news.Content;
                existingNews.ContentFa = news.ContentFa;
                existingNews.PublishDate = news.PublishDate;
                existingNews.GalleryImages = galleryList;

                _context.Update(existingNews);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            return View(news);
        }

        //    public async Task<IActionResult> Edit(
        //int id,
        //[Bind("Id,Title,TitleFa,Content,ContentFa,ImagePath,PublishDate")]
        //News news,
        //IFormFile? imageFile)
        //    {
        //        if (id != news.Id)
        //            return NotFound();

        //        if (ModelState.IsValid)
        //        {
        //            try
        //            {
        //                // دریافت نسخه‌ی قبلی برای مقایسه و حذف عکس قبلی در صورت نیاز
        //                var existingNews = await _context.News.AsNoTracking().FirstOrDefaultAsync(n => n.Id == id);
        //                if (existingNews == null)
        //                    return NotFound();

        //                // اگر عکس جدید آپلود شده
        //                if (imageFile != null && imageFile.Length > 0)
        //                {
        //                    // حذف عکس قبلی (در صورت وجود)
        //                    if (!string.IsNullOrEmpty(existingNews.MainImagePath))
        //                    {
        //                        var oldPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", existingNews.MainImagePath.TrimStart('/'));
        //                        if (System.IO.File.Exists(oldPath))
        //                            System.IO.File.Delete(oldPath);
        //                    }

        //                    // ذخیره عکس جدید
        //                    var folder = Path.Combine("wwwroot", "images", "news");
        //                    if (!Directory.Exists(folder))
        //                        Directory.CreateDirectory(folder);

        //                    var fileName = Guid.NewGuid() + Path.GetExtension(imageFile.FileName);
        //                    var filePath = Path.Combine(folder, fileName);
        //                    using (var stream = new FileStream(filePath, FileMode.Create))
        //                    {
        //                        await imageFile.CopyToAsync(stream);
        //                    }

        //                    news.MainImagePath = "/images/news/" + fileName;
        //                }
        //                else
        //                {
        //                    // اگر عکس جدیدی انتخاب نشده، عکس قبلی حفظ شود
        //                    news.MainImagePath = existingNews.MainImagePath;
        //                }

        //                // ذخیره تغییرات
        //                _context.Update(news);
        //                await _context.SaveChangesAsync();

        //                TempData["Success"] = "News updated successfully.";
        //                return RedirectToAction(nameof(Index));
        //            }
        //            catch (DbUpdateConcurrencyException)
        //            {
        //                if (!NewsExists(news.Id))
        //                    return NotFound();
        //                else
        //                    throw;
        //            }
        //        }

        //        return View(news);
        //    }

        [Authorize(Roles = "Admin,GroupLeader")]
        // GET: News/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var news = await _context.News
                .FirstOrDefaultAsync(m => m.Id == id);
            if (news == null)
            {
                return NotFound();
            }

            return View(news);
        }
        [Authorize(Roles = "Admin,GroupLeader")]
        // POST: News/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        //public async Task<IActionResult> DeleteConfirmed(int id)
        //{
        //    var news = await _context.News.FindAsync(id);
        //    if (news != null)
        //    {
        //        if (!string.IsNullOrEmpty(news.MainImagePath))
        //        {
        //            var oldPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", news.MainImagePath.TrimStart('/'));
        //            if (System.IO.File.Exists(oldPath))
        //                System.IO.File.Delete(oldPath);
        //        }
        //        _context.News.Remove(news);
        //    }

        //    await _context.SaveChangesAsync();
        //    return RedirectToAction(nameof(Index));
        //}

        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var news = await _context.News.FirstOrDefaultAsync(n => n.Id == id);
            if (news == null)
                return NotFound();

            // 🔹 حذف عکس اصلی
            if (!string.IsNullOrEmpty(news.MainImagePath))
            {
                var mainPath = Path.Combine("wwwroot", news.MainImagePath.TrimStart('/'));
                if (System.IO.File.Exists(mainPath))
                    System.IO.File.Delete(mainPath);
            }

            // 🔹 حذف عکس‌های گالری
            if (news.GalleryImages != null && news.GalleryImages.Any())
            {
                foreach (var img in news.GalleryImages)
                {
                    var imgPath = Path.Combine("wwwroot", img.TrimStart('/'));
                    if (System.IO.File.Exists(imgPath))
                        System.IO.File.Delete(imgPath);
                }
            }

            _context.News.Remove(news);
            await _context.SaveChangesAsync();

            TempData["Success"] = "News and its images were deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        private bool NewsExists(int id)
        {
            return _context.News.Any(e => e.Id == id);
        }
    }
}
