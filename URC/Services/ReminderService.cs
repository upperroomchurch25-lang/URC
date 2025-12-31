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


