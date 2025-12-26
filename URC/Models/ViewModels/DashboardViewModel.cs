namespace URC.Models.ViewModels
{
    public class DashboardViewModel
    {
        // Summary
        public int UsersCount { get; set; }
        public int RolesCount { get; set; }
        public int EventsCount { get; set; }
        public int AbsencesCount { get; set; }

        // Attendance trend
        public List<string> Weeks { get; set; } = new();
        public List<int> PresentTrend { get; set; } = new();
        public List<int> AbsentTrend { get; set; } = new();

        // Roles
        public List<string> RoleNames { get; set; } = new();
        public List<int> RoleCounts { get; set; } = new();

        // Reminder logs
        public ReminderLog LatestLog { get; set; }
        public List<ReminderLog> Logs { get; set; } = new();
        public List<ReminderLog> RecentLogs { get; set; } = new();
        //public int UsersCount { get; set; }
        //public int RolesCount { get; set; }
        //public int EventsCount { get; set; }
        //public int AbsencesCount { get; set; }

        //public List<string> Weeks { get; set; }
        //public List<int> PresentTrend { get; set; }
        //public List<int> AbsentTrend { get; set; }

        //public List<string> RoleNames { get; set; }
        //public List<int> RoleCounts { get; set; }

        //public List<string> SendDates { get; set; }
        //public List<int> SendEmailCounts { get; set; }
        //public List<int> SendSmsCounts { get; set; }

        //public ReminderLog LatestLog { get; set; }
    }

}
