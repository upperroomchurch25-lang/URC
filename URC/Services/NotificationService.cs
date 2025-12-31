using FluentEmail.Core;
using FluentEmail.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Twilio;
using Twilio.Rest.Api.V2010.Account;
using Twilio.Types;
using URC.Data;
using URC.Models;


namespace URC.Services
{
    public class NotificationService
    {
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _config;
        private readonly IFluentEmailFactory _emailFactory;
        private readonly ILogger<NotificationService> _logger;

        public NotificationService(
            ApplicationDbContext context,
            IConfiguration config,
            IFluentEmailFactory emailFactory,
            ILogger<NotificationService> logger)
        {
            _context = context;
            _config = config;
            _emailFactory = emailFactory;
            _logger = logger;
        }

        public async Task SendCustomEmailAsync(string to, string subject, string htmlBody)
        {
            try
            {
                var email = _emailFactory.Create();
                await email.To(to)
                           .Subject(subject)
                           .Body(htmlBody, true)
                           .SendAsync();
                _logger.LogInformation($"📧 Custom email sent to {to}");
            }
            catch (Exception ex)
            {
                _logger.LogError($"❌ Email error ({to}): {ex.Message}");
            }
        }

        /// <summary>
        /// ارسال یادآوری برای اعضای برنامه کلیسا (قابل استفاده در حالت خودکار یا دستی)
        /// </summary>
        public async Task<(int emailCount, int smsCount, List<string> errors)> SendReminderAsync(
            ChurchSchedule schedule,
            bool sendEmail = true,
            bool sendSms = true,
            bool logToDb = false,
            bool includeConfirmationLinks = false) // 👈 حالت جدید برای لینک تأیید
        {
            int emailCount = 0;
            int smsCount = 0;
            List<string> errors = new();

            if (schedule.Assignments == null || !schedule.Assignments.Any())
                return (0, 0, new List<string> { "No assignments found." });

            if (sendSms)
            {
                TwilioClient.Init(
                    _config["Twilio:AccountSid"],
                    _config["Twilio:AuthToken"]
                );
            }

            foreach (var assign in schedule.Assignments)
            {
                var user = assign.User;
                if (user == null)
                    continue;

                string plainMessage =
                    $"یادآوری: سرویس {schedule.ServiceDate:dddd, dd MMM yyyy} ساعت {schedule.ServiceDate:HH:mm}\n" +
                    $"نقش شما: {assign.ChurchRole?.NameEn ?? "N/A"}";

                // 🔗 اگر گزینه فعال باشد، لینک تأیید بساز
                string confirmLink = null;
                string declineLink = null;

                if (includeConfirmationLinks)
                {
                    confirmLink = $"{_config["AppSettings:BaseUrl"]}/ConfirmAttendance/{assign.ConfirmationToken}";
                    declineLink = $"{confirmLink}?status=absent";
                }

                // 💌 متن HTML ایمیل
                string htmlBody = $@"
                    <h3>📅 Church Reminder</h3>
                    <p>Dear {user.FullName ?? user.UserName},</p>
                    <p>This is your personal reminder for the upcoming service:</p>
                    <ul>
                        <li><strong>Date:</strong> {schedule.ServiceDate:dddd, MMM dd}</li>
                        <li><strong>Time:</strong> {schedule.ServiceDate:HH:mm}</li>
                        <li><strong>Your Role:</strong> {assign.ChurchRole?.NameEn ?? "N/A"}</li>
                        <li><strong>نقش شما:</strong> {assign.ChurchRole?.NameFa ?? "N/A"}</li>
                    </ul>";

                if (includeConfirmationLinks)
                {
                    htmlBody += $@"
                    <p>Please confirm your attendance:</p>
                    <p>
                        <a href='{confirmLink}' 
                           style='background:#28a745;color:#fff;padding:10px 16px;border-radius:6px;text-decoration:none;'>✅ Confirm</a>
                        &nbsp;&nbsp;
                        <a href='{declineLink}' 
                           style='background:#dc3545;color:#fff;padding:10px 16px;border-radius:6px;text-decoration:none;'>❌ Decline</a>
                    </p>";
                }

                htmlBody += "<p><em>— URC Church Team</em></p>";

                // --- Email ---
                if (sendEmail && !string.IsNullOrEmpty(user.Email))
                {
                    try
                    {
                        var email = _emailFactory.Create();
                        await email
                            .To(user.Email)
                            .Subject($"⛪ Church Service Reminder - {schedule.ServiceDate:MMM dd}")
                            .Body(htmlBody, true)
                            .SendAsync();

                        emailCount++;
                        _logger.LogInformation($"📧 Email sent to {user.Email}");
                    }
                    catch (Exception ex)
                    {
                        errors.Add($"Email {user.Email}: {ex.Message}");
                    }
                }

                // --- SMS ---
                if (sendSms && !string.IsNullOrEmpty(user.PhoneNumber))
                {
                    try
                    {
                        MessageResource.Create(
                            to: new PhoneNumber(user.PhoneNumber),
                            from: new PhoneNumber(_config["Twilio:FromNumber"]),
                            body: plainMessage
                        );

                        smsCount++;
                        _logger.LogInformation($"📱 SMS sent to {user.PhoneNumber}");
                    }
                    catch (Exception ex)
                    {
                        errors.Add($"SMS {user.PhoneNumber}: {ex.Message}");
                    }
                }
            }

            // --- Log results ---
            if (logToDb)
            {
                var log = new ReminderLog
                {
                    ServiceDate = schedule.ServiceDate,
                    EmailsSent = emailCount,
                    SmsSent = smsCount,
                    Errors = errors.Any() ? string.Join(" | ", errors) : null
                };

                _context.ReminderLogs.Add(log);
                await _context.SaveChangesAsync();
            }

            return (emailCount, smsCount, errors);
        }
    }
}
