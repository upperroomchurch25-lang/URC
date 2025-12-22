using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using URC.Data;
using URC.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace URC.Services
{
    public class ReminderService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<ReminderService> _logger;
        private readonly IConfiguration _config;

        public ReminderService(IServiceProvider serviceProvider, ILogger<ReminderService> logger, IConfiguration config)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
            _config = config;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("🔔 ReminderService started.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    // منتظر بمان تا ساعت ۲۳ شب
                    await WaitUntilNextRun(23);

                    _logger.LogInformation("⏰ Running SendRemindersAsync()...");
                    await SendRemindersAsync();

                    // بعد از اجرا، ۲۴ ساعت صبر کن تا تکرار نشه
                    await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
                }
                catch (TaskCanceledException)
                {
                    _logger.LogInformation("🛑 ReminderService stopped.");
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "❌ Error in ReminderService main loop.");
                    await Task.Delay(TimeSpan.FromMinutes(10), stoppingToken); // اگر خطا داشت، ۱۰ دقیقه بعد دوباره تلاش کند
                }
            }
        }

        /// <summary>
        /// منتظر می‌ماند تا ساعت خاصی (مثلاً ۲۳:۰۰) برسد
        /// </summary>
        private async Task WaitUntilNextRun(int hour = 23)
        {
            var now = DateTime.Now;
            var next = now.Date.AddDays(now.Hour >= hour ? 1 : 0).AddHours(hour);
            var delay = next - now;
            _logger.LogInformation($"⏳ Waiting until {next}");
            await Task.Delay(delay);
        }

        /// <summary>
        /// ارسال یادآوری‌ها برای سرویس‌های فردا
        /// </summary>
        private async Task SendRemindersAsync()
        {
            using var scope = _serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var notificationService = scope.ServiceProvider.GetRequiredService<NotificationService>();

            var tomorrow = DateTime.Today.AddDays(1);

            // فقط برنامه‌هایی که تایید نهایی شدند و هنوز ReminderSent = false دارند
            var schedules = await context.ChurchSchedules
                .Include(s => s.Assignments)
                    .ThenInclude(a => a.User)
                .Include(s => s.Assignments)
                    .ThenInclude(a => a.ChurchRole)
                .Where(s => s.ServiceDate.Date == tomorrow.Date && s.IsConfirmed && !s.ReminderSent)
                .ToListAsync();

            if (!schedules.Any())
            {
                _logger.LogInformation("📭 No confirmed schedules found for tomorrow.");
                return;
            }

            int totalEmails = 0;
            int totalSms = 0;
            List<string> totalErrors = new();

            foreach (var schedule in schedules)
            {
                try
                {
                    // var (emails, sms, errors) = await notificationService.SendReminderAsync(schedule, logToDb: true);
                    var (emails, sms, errors) = await notificationService.SendReminderAsync(schedule, sendEmail: true, sendSms: true, logToDb: true);
                    totalEmails += emails;
                    totalSms += sms;
                    if (errors.Any()) totalErrors.AddRange(errors);

                    schedule.ReminderSent = true;
                    await context.SaveChangesAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"❌ Error sending reminder for schedule {schedule.Id}");
                    totalErrors.Add($"Schedule {schedule.Id}: {ex.Message}");
                }
            }

            // ثبت گزارش کلی در ReminderLogs
            var log = new ReminderLog
            {
                ServiceDate = tomorrow,
                EmailsSent = totalEmails,
                SmsSent = totalSms,
                Errors = totalErrors.Any() ? string.Join(" | ", totalErrors) : null
            };

            context.ReminderLogs.Add(log);
            await context.SaveChangesAsync();

            _logger.LogInformation($"✅ ReminderService completed: {totalEmails} emails, {totalSms} SMS sent for {tomorrow:dd MMM yyyy}");
        }
    }
}


//using Microsoft.Extensions.Hosting;
//using Microsoft.Extensions.DependencyInjection;
//using Twilio;
//using Twilio.Rest.Api.V2010.Account;
//using Twilio.Types;
//using URC.Data;
//using URC.Models;
//using Microsoft.EntityFrameworkCore;
//using FluentEmail.Core;
//using System.Net;

//namespace URC.Services
//{
//    public class ReminderService : BackgroundService
//    {
//        private readonly IServiceProvider _serviceProvider;
//        private readonly IConfiguration _config;
//        private readonly ILogger<ReminderService> _logger;

//        public ReminderService(IServiceProvider serviceProvider, IConfiguration config, ILogger<ReminderService> logger)
//        {
//            _serviceProvider = serviceProvider;
//            _config = config;
//            _logger = logger;
//        }

//        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
//        {
//            while (!stoppingToken.IsCancellationRequested)
//            {
//                await WaitUntilNextRun(23);
//                //await SendReminders();
//                await SendRemindersAsync();
//                await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
//            }
//        }
//        private async Task WaitUntilNextRun(int hour = 20)
//        {
//            var now = DateTime.Now;
//            var next = now.Date.AddDays(now.Hour >= hour ? 1 : 0).AddHours(hour);
//            var delay = next - now;
//            await Task.Delay(delay);
//        }

//        private async Task SendRemindersAsync()
//        {
//            using var scope = _serviceProvider.CreateScope();
//            var _context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
//            var _emailSender = scope.ServiceProvider.GetRequiredService<IFluentEmail>();

//            var tomorrow = DateTime.Today.AddDays(1);

//            var schedules = await _context.ChurchSchedules
//                .Include(s => s.Assignments)
//                    .ThenInclude(a => a.User)
//                .Include(s => s.Assignments)
//                    .ThenInclude(a => a.ChurchRole)
//                .Where(s => s.ServiceDate.Date == tomorrow.Date && s.IsConfirmed)
//                .ToListAsync();

//            if (!schedules.Any())
//            {
//                _logger.LogInformation("⏳ No confirmed schedules for tomorrow.");
//                return;
//            }

//            // ✅ Twilio Init
//            TwilioClient.Init(
//                _config["Twilio:AccountSid"],
//                _config["Twilio:AuthToken"]
//            );
//            int emailCount = 0;
//            int smsCount = 0;
//            List<string> errorList = new();

//            foreach (var schedule in schedules)
//            {
//                foreach (var assign in schedule.Assignments)
//                {
//                    var user = assign.User;
//                    if (user == null)
//                        continue;

//                    string msg = $"یادآوری: فردا ({schedule.ServiceDate:dddd, MMM dd}) ساعت {schedule.ServiceDate:HH:mm} سرویس کلیسا برگزار می‌شود.\nنقش شما: {assign.ChurchRole.NameEn}";

//                    // --- ارسال پیامک ---
//                    try
//                    {
//                        if (!string.IsNullOrEmpty(user.PhoneNumber))
//                        {
//                            MessageResource.Create(
//                                to: new PhoneNumber(user.PhoneNumber),
//                                from: new PhoneNumber(_config["Twilio:FromNumber"]),
//                                body: msg
//                            );
//                            smsCount++;
//                            _logger.LogInformation($"📱 SMS sent to {user.PhoneNumber}");
//                        }
//                    }
//                    catch (Exception ex)
//                    {
//                        errorList.Add($"SMS {user.UserName}: {ex.Message}");
//                    }

//                    // --- ارسال ایمیل ---
//                    try
//                    {
//                        if (!string.IsNullOrEmpty(user.Email))
//                        {
//                            var htmlBody = $@"
//                                <h3>📅 Church Reminder</h3>
//                                <p>Dear {user.FullName ?? user.UserName},</p>
//                                <p>This is a reminder for tomorrow’s service:</p>
//                                <ul>
//                                    <li><strong>Date:</strong> {schedule.ServiceDate:dddd, MMM dd}</li>
//                                    <li><strong>Time:</strong> {schedule.ServiceDate:HH:mm}</li>
//                                    <li><strong>Your Role:</strong> {assign.ChurchRole.NameEn}</li>
//                                </ul>
//                                <p>God bless you!</p>
//                                <p><em>— URC Church Team</em></p>";

//                            await _emailSender
//                                .To(user.Email)
//                                .Subject("⛪ Church Service Reminder")
//                                .Body(htmlBody, true)
//                                .SendAsync();
//                            emailCount++;
//                            _logger.LogInformation($"📧 Email sent to {user.Email}");
//                        }
//                    }
//                    catch (Exception ex)
//                    {
//                        errorList.Add($"Email {user.UserName}: {ex.Message}");
//                    }
//                }
//                var log = new ReminderLog
//                {
//                    ServiceDate = tomorrow,
//                    EmailsSent = emailCount,
//                    SmsSent = smsCount,
//                    Errors = errorList.Any() ? string.Join(" | ", errorList) : null
//                };

//                _context.ReminderLogs.Add(log);
//                await _context.SaveChangesAsync();
//                schedule.ReminderSent = true;
//                await _context.SaveChangesAsync();
//            }



//        }
//    }
//}
