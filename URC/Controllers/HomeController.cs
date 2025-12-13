using FluentEmail.Core;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using URC.Data;
using URC.Models;

namespace URC.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ApplicationDbContext _context;
        private readonly IFluentEmail _emailSender;

        public HomeController(ILogger<HomeController> logger, ApplicationDbContext context, IFluentEmail emailSender)
        {
            _logger = logger;
            _context = context;
            _emailSender = emailSender;
        }

        //public IActionResult Index()
        //{
        //    return View();
        //}

        public IActionResult Privacy()
        {
            return View();
        }
        public IActionResult About()
        {
            return View();
        }
        //public IActionResult Contact()
        //{
        //    return View();
        //}

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        public async Task<IActionResult> Index()
        {
            var latestNews = await _context.News
                .OrderByDescending(n => n.PublishDate)
                .Take(3)
                .ToListAsync();

            var upcomingEvents = await _context.Events
                .Where(e => e.EventDate >= DateTime.Now)
                .OrderBy(e => e.EventDate)
                .Take(3)
                .ToListAsync();

            ViewBag.News = latestNews;
            ViewBag.Events = upcomingEvents;
            ViewBag.MembersCount = _context.Members.Count();

            return View();
        }


        [HttpGet]
        public IActionResult Contact()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Contact(ContactMessage model)
        {
            if (ModelState.IsValid)
            {
                _context.ContactMessages.Add(model);
                await _context.SaveChangesAsync();

                // ارسال ایمیل
                await _emailSender
                    .To("pastor@church.com")
                    .Subject("New Contact Message")
                    .Body($"From: {model.Name} ({model.Email})\n\n{model.Message}")
                    .SendAsync();

                ViewBag.Success = true;
                return View();
            }

            return View(model);
        }
    }
}
