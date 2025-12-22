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
        private readonly IFluentEmailFactory _emailFactory; // 👈 تغییر مهم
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

        public async Task<(int emailCount, int smsCount, List<string> errors)> SendReminderAsync(
            ChurchSchedule schedule,
            bool sendEmail = true,
            bool sendSms = true,
            bool logToDb = false)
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
                if (user == null) continue;

                string plainMessage =
                    $"یادآوری: سرویس {schedule.ServiceDate:dddd, dd MMM yyyy} ساعت {schedule.ServiceDate:HH:mm}\n" +
                    $"نقش شما: {assign.ChurchRole?.NameEn ?? "N/A"}";

                string htmlBody = $@"
                    <h3>📅 Church Reminder</h3>
                    <p>Dear {user.FullName ?? user.UserName},</p>
                    <p>This is your personal reminder for the upcoming service:</p>
                    <ul>
                        <li><strong>Date:</strong> {schedule.ServiceDate:dddd, MMM dd}</li>
                        <li><strong>Time:</strong> {schedule.ServiceDate:HH:mm}</li>
                        <li><strong>Your Role:</strong> {assign.ChurchRole?.NameEn ?? "N/A"}</li>
                        <li><strong>نقش شما:</strong> {assign.ChurchRole?.NameFa ?? "N/A"}</li>
                    </ul>
                    <p>God bless you!</p>
                    <p><em>— URC Church Team</em></p>";

                // --- Email ---
                if (sendEmail && !string.IsNullOrEmpty(user.Email))
                {
                    try
                    {
                        // 👇 اینجا نمونه جدید از ایمیل ساخته میشه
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

            // --- Log results (اختیاری)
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

//using FluentEmail.Core;
//using Microsoft.EntityFrameworkCore;
//using Microsoft.Extensions.Configuration;
//using Microsoft.Extensions.Logging;
//using System;
//using System.Collections.Generic;
//using System.Linq;
//using System.Threading.Tasks;
//using Twilio;
//using Twilio.Rest.Api.V2010.Account;
//using Twilio.Types;
//using URC.Data;
//using URC.Models;

//namespace URC.Services
//{
//    public class NotificationService
//    {
//        private readonly ApplicationDbContext _context;
//        private readonly IConfiguration _config;
//        private readonly IFluentEmail _emailSender;
//        private readonly ILogger<NotificationService> _logger;

//        public NotificationService(ApplicationDbContext context, IConfiguration config, IFluentEmail emailSender, ILogger<NotificationService> logger)
//        {
//            _context = context;
//            _config = config;
//            _emailSender = emailSender;
//            _logger = logger;
//        }

//        /// <summary>
//        /// ارسال یادآوری برای اعضای یک برنامه خاص
//        /// </summary>
//        public async Task<(int emailCount, int smsCount, List<string> errors)> SendReminderAsync(
//            ChurchSchedule schedule,
//            bool sendEmail = true,
//            bool sendSms = true,
//            bool logToDb = false)
//        {
//            int emailCount = 0;
//            int smsCount = 0;
//            List<string> errors = new();

//            if (schedule.Assignments == null || !schedule.Assignments.Any())
//                return (0, 0, new List<string> { "No assignments found." });

//            if (sendSms)
//            {
//                TwilioClient.Init(
//                    _config["Twilio:AccountSid"],
//                    _config["Twilio:AuthToken"]
//                );
//            }

//            foreach (var assign in schedule.Assignments)
//            {
//                var user = assign.User;
//                if (user == null)
//                    continue;

//                string plainMessage =
//                    $"یادآوری: فردا ({schedule.ServiceDate:dddd, dd MMM yyyy}) ساعت {schedule.ServiceDate:HH:mm}\n" +
//                    $"نقش شما: {assign.ChurchRole?.NameEn ?? "N/A"}";

//                string htmlBody = $@"
//                    <h3>📅 Church Reminder</h3>
//                    <p>Dear {user.FullName ?? user.UserName},</p>
//                    <p>This is a reminder for tomorrow’s service:</p>
//                    <ul>
//                        <li><strong>Date:</strong> {schedule.ServiceDate:dddd, MMM dd}</li>
//                        <li><strong>Time:</strong> {schedule.ServiceDate:HH:mm}</li>
//                        <li><strong>Your Role:</strong> {assign.ChurchRole?.NameEn ?? "N/A"}</li>
//                    </ul>
//                    <p>God bless you!</p>
//                    <p><em>— URC Church Team</em></p>";

//                // --- Email ---
//                if (sendEmail && !string.IsNullOrEmpty(user.Email))
//                {
//                    try
//                    {

//                        await _emailSender
//                            .To(user.Email)
//                            .Subject("⛪ Church Service Reminder")
//                            .Body(htmlBody, true)
//                            .SendAsync();

//                        emailCount++;
//                        _logger.LogInformation($"📧 Email sent to {user.Email}");
//                    }
//                    catch (Exception ex)
//                    {
//                        errors.Add($"Email {user.Email}: {ex.Message}");
//                    }
//                }

//                // --- SMS ---
//                if (sendSms && !string.IsNullOrEmpty(user.PhoneNumber))
//                {
//                    try
//                    {
//                        MessageResource.Create(
//                            to: new PhoneNumber(user.PhoneNumber),
//                            from: new PhoneNumber(_config["Twilio:FromNumber"]),
//                            body: plainMessage
//                        );

//                        smsCount++;
//                        _logger.LogInformation($"📱 SMS sent to {user.PhoneNumber}");
//                    }
//                    catch (Exception ex)
//                    {
//                        errors.Add($"SMS {user.PhoneNumber}: {ex.Message}");
//                    }
//                }
//            }

//            // ثبت در ReminderLogs (اختیاری)
//            if (logToDb)
//            {
//                var log = new ReminderLog
//                {
//                    ServiceDate = schedule.ServiceDate,
//                    EmailsSent = emailCount,
//                    SmsSent = smsCount,
//                    Errors = errors.Any() ? string.Join(" | ", errors) : null
//                };

//                _context.ReminderLogs.Add(log);
//                await _context.SaveChangesAsync();
//            }

//            return (emailCount, smsCount, errors);
//        }
//    }
//}


////using FluentEmail.Core;
////using Microsoft.Extensions.Configuration;
////using Microsoft.Extensions.Logging;
////using Twilio;
////using Twilio.Rest.Api.V2010.Account;
////using Twilio.Types;
////using URC.Data;
////using URC.Models;
////using Microsoft.EntityFrameworkCore;

////namespace URC.Services
////{
////    public class NotificationService
////    {
////        private readonly ApplicationDbContext _context;
////        private readonly IFluentEmail _emailSender;
////        private readonly IConfiguration _config;
////        private readonly ILogger<NotificationService> _logger;

////        public NotificationService(
////            ApplicationDbContext context,
////            IFluentEmail emailSender,
////            IConfiguration config,
////            ILogger<NotificationService> logger)
////        {
////            _context = context;
////            _emailSender = emailSender;
////            _config = config;
////            _logger = logger;
////        }

////        /// <summary>
////        /// ارسال یادآوری سرویس کلیسا (برای حالت خودکار و دستی)
////        /// </summary>
////        /// <param name="schedule">برنامه‌ی کلیسا</param>
////        /// <param name="sendEmail">آیا ایمیل ارسال شود؟</param>
////        /// <param name="sendSms">آیا پیامک ارسال شود؟</param>
////        /// <param name="logToDb">آیا نتیجه در ReminderLogs ذخیره شود؟</param>
////        public async Task<(int emails, int sms, List<string> errors)> SendReminderAsync(
////            ChurchSchedule schedule,
////            bool sendEmail = true,
////            bool sendSms = true,
////            bool logToDb = false)
////        {
////            int emailCount = 0;
////            int smsCount = 0;
////            List<string> errorList = new();

////            try
////            {
////                if (sendSms)
////                {
////                    TwilioClient.Init(
////                        _config["Twilio:AccountSid"],
////                        _config["Twilio:AuthToken"]
////                    );
////                }

////                foreach (var assign in schedule.Assignments)
////                {
////                    var user = assign.User;
////                    if (user == null)
////                        continue;

////                    string messageBody = $"  Reminder: Tomorrow ({schedule.ServiceDate:dddd, MMM dd}) at {schedule.ServiceDate:HH:mm}\n" +
////                                         $"Your role: {assign.ChurchRole.NameEn}";

////                    // --- SMS ---
////                    if (sendSms && !string.IsNullOrEmpty(user.PhoneNumber))
////                    {
////                        try
////                        {
////                            await MessageResource.CreateAsync(
////                                to: new PhoneNumber(user.PhoneNumber),
////                                from: new PhoneNumber(_config["Twilio:FromNumber"]),
////                                body: messageBody
////                            );
////                            smsCount++;
////                            _logger.LogInformation($"  SMS sent to {user.PhoneNumber}");
////                        }
////                        catch (Exception ex)
////                        {
////                            errorList.Add($"SMS {user.UserName}: {ex.Message}");
////                        }
////                    }

////                    // --- Email ---
////                    if (sendEmail && !string.IsNullOrEmpty(user.Email))
////                    {
////                        try
////                        {
////                            var htmlBody = $@"
////                                <h3>  Church Reminder</h3>
////                                <p>Dear {user.FullName ?? user.UserName},</p>
////                                <p>This is a reminder for tomorrow’s service:</p>
////                                <ul>
////                                    <li><strong>Date:</strong> {schedule.ServiceDate:dddd, MMM dd}</li>
////                                    <li><strong>Time:</strong> {schedule.ServiceDate:HH:mm}</li>
////                                    <li><strong>Your Role:</strong> {assign.ChurchRole.NameEn}</li>
////                                </ul>
////                                <p>God bless you!</p>
////                                <p><em>— URC Church Team</em></p>";

////                            await _emailSender
////                                .To(user.Email)
////                                .Subject("  Church Service Reminder")
////                                .Body(htmlBody, true)
////                                .SendAsync();

////                            emailCount++;
////                            _logger.LogInformation($"  Email sent to {user.Email}");
////                        }
////                        catch (Exception ex)
////                        {
////                            errorList.Add($"Email {user.UserName}: {ex.Message}");
////                        }
////                    }
////                }

////                // ثبت گزارش در دیتابیس
////                if (logToDb)
////                {
////                    var log = new ReminderLog
////                    {
////                        ServiceDate = schedule.ServiceDate,
////                        EmailsSent = emailCount,
////                        SmsSent = smsCount,
////                        Errors = errorList.Any() ? string.Join(" | ", errorList) : null
////                    };

////                    _context.ReminderLogs.Add(log);
////                    await _context.SaveChangesAsync();
////                }
////            }
////            catch (Exception ex)
////            {
////                _logger.LogError(ex, "  Error in SendReminderAsync()");
////                errorList.Add(ex.Message);
////            }

////            return (emailCount, smsCount, errorList);
////        }
////    }
////}
