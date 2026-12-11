namespace SRC_Form.Models
{
    /// <summary>The three kinds of account the system supports.</summary>
    public static class Roles
    {
        public const string Student = "Student";
        public const string Staff = "Staff";   // e.g. Campus Protection Services
        public const string Src = "SRC";

        /// <summary>SRC members and staff can view and manage incident reports.</summary>
        public static bool CanManageIncidents(string role)
        {
            return role == Src || role == Staff;
        }

        /// <summary>Only SRC members can approve access requests and change people's roles.</summary>
        public static bool CanManageUsers(string role)
        {
            return role == Src;
        }

        /// <summary>Display name used in the app ("SRC member" reads better than "SRC").</summary>
        public static string DisplayName(string role)
        {
            return role == Src ? "SRC member" : role;
        }

        public static readonly string[] All = { Student, Staff, Src };

        /// <summary>Only SRC members can post and delete alerts and notices.</summary>
        public static bool CanPostAlerts(string role)
        {
            return role == Src;
        }
    }

    public static class RequestDecisions
    {
        public const string Approved = "Approved";
        public const string Declined = "Declined";
    }

    public static class IncidentStatus
    {
        public const string Open = "Open";
        public const string InProgress = "In Progress";
        public const string Escalated = "Escalated";
        public const string Solved = "Solved";
        public const string Closed = "Closed";

        public static readonly string[] All = { Open, InProgress, Escalated, Solved, Closed };

        /// <summary>Statuses a handler can choose. ("Escalated" is only kept for reports made by older versions.)</summary>
        public static readonly string[] Choosable = { Open, InProgress, Solved, Closed };
    }

    /// <summary>Types of safety incident. Each one goes to a university unit (see Routing).</summary>
    public static class IncidentTypes
    {
        public const string Gbv = "GBV / sexual assault";
        public const string SexualHarassment = "Sexual harassment";
        public const string Theft = "Theft";
        public const string Assault = "Assault";
        public const string Vandalism = "Vandalism";
        public const string Suspicious = "Suspicious Activity";
        public const string Bullying = "Bullying";
        public const string Distress = "Emotional distress";
        public const string HivStigma = "HIV stigma";
        public const string DisabilityAccess = "Disability access";
        public const string Medical = "Medical Emergency";
        public const string Other = "Other";

        public static readonly string[] All =
        {
            Gbv, SexualHarassment, Theft, Assault, Vandalism, Suspicious,
            Bullying, Distress, HivStigma, DisabilityAccess, Medical, Other
        };

        /// <summary>Type given to requests sent with the SOS button (not offered on the report form).</summary>
        public const string Sos = "SOS - needs help now";

        /// <summary>Safety types plus student-issue categories, for filters.</summary>
        public static string[] Everything
        {
            get
            {
                string[] all = new string[All.Length + IssueCategories.All.Length];
                All.CopyTo(all, 0);
                IssueCategories.All.CopyTo(all, All.Length);
                return all;
            }
        }
    }

    /// <summary>Campus areas a student can pick when reporting where something happened.</summary>
    public static class IncidentLocations
    {
        public const string NotSure = "Not sure / other";

        public static readonly string[] All =
        {
            "Residence",
            "Library",
            "Lecture halls",
            "Dining hall",
            "Sports grounds",
            "Parking area",
            "Campus gates",
            "Walkways / paths",
            "Off campus",
            NotSure
        };
    }

    /// <summary>Who a broadcast notification is for.</summary>
    public static class Audiences
    {
        public const string Everyone = "all";
        public const string Responders = "responders"; // Staff and SRC
        public const string SrcOnly = "src";

        /// <summary>The audiences a user with this role belongs to.</summary>
        public static string[] For(string role)
        {
            if (role == Roles.Src) return new[] { Everyone, Responders, SrcOnly };
            if (role == Roles.Staff) return new[] { Everyone, Responders };
            return new[] { Everyone };
        }
    }

    public static class AlertCategories
    {
        public static readonly string[] All =
        {
            "GBV",
            "Theft",
            "General Notices",
            "Daily Updates",
            "Events"
        };
    }
}
