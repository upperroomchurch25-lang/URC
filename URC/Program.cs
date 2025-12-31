using Microsoft.AspNetCore.Identity;
using URC.Models;
using URC.Data;
using Microsoft.EntityFrameworkCore;
using URC.Data;
using URC.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Identity.UI.Services;
using URC.Services;
using Microsoft.AspNetCore.Localization;
using System.Globalization;
using Microsoft.Extensions.Localization;
using System.Net.Mail;
using Rotativa.AspNetCore;
using FluentEmail.Core;
using FluentEmail.Razor;
using FluentEmail.Smtp;
using System.Net;
using System.Net.Mail;
var builder = WebApplication.CreateBuilder(args);

// ... Services اضافه کردن

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.SignIn.RequireConfirmedAccount = true;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders(); // ✅ برای Email Confirm و Reset Password


//builder.Services.AddDefaultIdentity<ApplicationUser>(options => options.SignIn.RequireConfirmedAccount = true).AddEntityFrameworkStores<ApplicationDbContext>();
//builder.Services.AddDatabaseDeveloperPageExceptionFilter();

//builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
//{
//    options.SignIn.RequireConfirmedAccount = true;
//})
//.AddEntityFrameworkStores<ApplicationDbContext>();
////.AddDefaultTokenProviders();
////.AddDefaultUI();
builder.Services.AddTransient<IEmailSender, EmailSender>();
builder.Services.AddRazorPages();
builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
builder.Services
    .AddFluentEmail("upperroom.church25@gmail.com", "Church Notifications")
    .AddRazorRenderer()
    .AddSmtpSender(() => new SmtpClient("smtp.gmail.com", 587)
    {
        Credentials = new NetworkCredential("upperroom.church25@gmail.com", "bovr ouej pzbp krxc"),
        EnableSsl = true, // ✅ اجباری برای Gmail
        DeliveryMethod = SmtpDeliveryMethod.Network,
        UseDefaultCredentials = false
    });
//builder.Services
//    .AddFluentEmail("no-reply@church.org", "Church Scheduler")
//    .AddSmtpSender("smtp.gmail.com", 587, "your-email@gmail.com", "your-password");
//builder.Services
//    .AddFluentEmail("info@church.com")
//    .AddSmtpSender(new SmtpClient("smtp.yourserver.com")
//    {
//        Port = 587,
//        Credentials = new System.Net.NetworkCredential("info@church.com", "YourPassword"),
//        EnableSsl = true,
//    });
builder.Services.AddControllersWithViews()
    .AddViewLocalization()
    .AddDataAnnotationsLocalization();
builder.Services.AddHostedService<URC.Services.ReminderService>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddControllersWithViews();
//builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
//builder.Services.AddControllersWithViews()
//    .AddViewLocalization()
//    .AddDataAnnotationsLocalization();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Identity/Account/Login";
    options.LogoutPath = "/Identity/Account/Logout";
    options.AccessDeniedPath = "/Identity/Account/AccessDenied"; // ✅ مسیر درست
});

var app = builder.Build();
var supportedCultures = new[]
{
    new CultureInfo("en"),
    new CultureInfo("fa")
};

var localizationOptions = new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture("fa"),
    SupportedCultures = supportedCultures,
    SupportedUICultures = supportedCultures
};
localizationOptions.RequestCultureProviders.Insert(0, new CookieRequestCultureProvider());

app.UseRequestLocalization(localizationOptions);
// -------------------------
// Async seeding roles & admin user
await SeedRolesAndAdminAsync(app);

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
   
       // app.UseDeveloperExceptionPage(); // 👈 فقط موقت برای پیدا کردن خطا
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();


app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute(
    name: "confirm-attendance",
     
    pattern: "ConfirmAttendance/{token?}",
    defaults: new { controller = "ConfirmAttendance", action = "Index" });

app.MapAreaControllerRoute(
    name: "Admin",
    areaName: "Admin",
    pattern: "Admin/{controller=Dashboard}/{action=Index}/{id?}");
app.MapAreaControllerRoute(
    name: "Volunteers",
    areaName: "Volunteers",
    pattern: "Volunteers/{controller=Dashboard}/{action=Index}/{id?}");

// 👇 مسیر عمومی سایت (پیش‌فرض)
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

//app.MapControllerRoute(
//    name: "default",
//    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapRazorPages();

// اگر داری از کنترلرها هم استفاده می‌کنی
app.MapDefaultControllerRoute();
var rootPath = app.Environment.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");

RotativaConfiguration.Setup(app.Environment.WebRootPath, "Rotativa");
app.Run();



// -------------------------
// متد async جدا برای ایجاد نقش‌ها و admin
async Task SeedRolesAndAdminAsync(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

    string[] roleNames = { "Admin", "Scheduler", "GroupGroupLeader", "Member" };

    foreach (var roleName in roleNames)
    {
        var roleExist = await roleManager.RoleExistsAsync(roleName);
        if (!roleExist)
            await roleManager.CreateAsync(new IdentityRole(roleName));
    }

    // ایجاد کاربر ادمین پیش‌فرض
    string adminEmail = "admin@church.local";
    string adminPassword = "Admin@123";

    var adminUser = await userManager.FindByEmailAsync(adminEmail);
    if (adminUser == null)
    {
        var user = new ApplicationUser
        {
            UserName = adminEmail,
            Email = adminEmail,
            EmailConfirmed = true

        };
        var result = await userManager.CreateAsync(user, adminPassword);
        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(user, "Admin");
        }
    }
}

