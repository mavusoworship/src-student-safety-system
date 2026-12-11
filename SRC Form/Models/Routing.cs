using System;
using System.Collections.Generic;

namespace SRC_Form.Models
{
    /// <summary>
    /// University support units that handle safety incidents. Every Staff account belongs to one unit
    /// and only sees that unit's cases.
    /// </summary>
    public static class Units
    {
        public const string Protection = "Protection Services";
        public const string Gbv = "GBV Prevention & Gender Diversity Office";
        public const string Counselling = "Student Counselling Unit (SCU)";
        public const string Hiv = "HIV & AIDS Unit";
        public const string Disability = "Disability Unit";
        public const string Health = "Health Care Centre";

        public static readonly string[] All = { Protection, Gbv, Counselling, Hiv, Disability, Health };

        /// <summary>Where the Safety &amp; Support coordinator sits (not a unit that handles cases itself).</summary>
        public const string Office = "Safety & Support Office";

        /// <summary>One line on what the unit deals with (shown when choosing a unit).</summary>
        public static string Describe(string unit)
        {
            switch (unit)
            {
                case Protection: return "Campus security: theft, assault, break-ins, suspicious people, SOS";
                case Gbv: return "Sexual assault, sexual harassment, abusive partners";
                case Counselling: return "Bullying, intimidation, emotional distress";
                case Hiv: return "HIV-related stigma or discrimination";
                case Disability: return "Disability discrimination or access problems";
                case Health: return "Injuries and medical emergencies";
                default: return "";
            }
        }
    }

    /// <summary>SRC portfolios (one campus). Every SRC account holds one position.</summary>
    public static class SrcPositions
    {
        public const string President = "President";
        public const string DeputyPresident = "Deputy President";
        public const string SecretaryGeneral = "Secretary General";
        public const string Treasurer = "Treasurer General";
        public const string Academic = "Academic Affairs Officer";
        public const string StudentServices = "Student Services Officer";
        public const string Residence = "Residence Officer";
        public const string Gender = "Transformation & Gender Officer";
        public const string Legal = "Legal & Constitutional Affairs Officer";
        public const string Sports = "Sports & Culture Officer";
        public const string Projects = "Projects & Entertainment Officer";

        public static readonly string[] All =
        {
            President, DeputyPresident, SecretaryGeneral, Treasurer, Academic, StudentServices,
            Residence, Gender, Legal, Sports, Projects
        };

        /// <summary>
        /// Seniors see every case, receive overdue cases and handle reports made by SRC members.
        /// An SRC account with no position yet (e.g. made before positions existed) counts as senior,
        /// so nobody gets locked out.
        /// </summary>
        public static bool IsSenior(string position)
        {
            return string.IsNullOrEmpty(position) || position == President || position == DeputyPresident;
        }
    }

    /// <summary>A report is either a safety incident (goes to a unit) or a student issue (goes to an SRC officer).</summary>
    public static class ReportKinds
    {
        public const string Safety = "Safety incident";
        public const string Issue = "Student issue";
    }

    /// <summary>Kinds of student issue (non-safety) a student can report to the SRC.</summary>
    public static class IssueCategories
    {
        public const string Academics = "Academics";
        public const string Funding = "Funding & NSFAS";
        public const string Residence = "Residence";
        public const string Gender = "Gender & discrimination";
        public const string Legal = "Rules, appeals & discipline";
        public const string Services = "Clinic, transport & food";
        public const string Sport = "Sport & societies";
        public const string Events = "Events & projects";
        public const string Other = "Other issue";

        public static readonly string[] All = { Academics, Funding, Residence, Gender, Legal, Services, Sport, Events, Other };

        public static bool Contains(string category)
        {
            return Array.IndexOf(All, category) >= 0;
        }

        /// <summary>Short help shown under the category chips.</summary>
        public static string Describe(string category)
        {
            switch (category)
            {
                case Academics: return "Marks, exams, lecturers, registration, missing results";
                case Funding: return "NSFAS, bursaries, allowances, fee blocks";
                case Residence: return "Rooms, maintenance, water or electricity, wardens";
                case Gender: return "Unfair treatment because of gender, race or anything else";
                case Legal: return "Rules, appeals and disciplinary matters";
                case Services: return "Clinic, transport, food and other services";
                case Sport: return "Sport, societies and culture";
                case Events: return "Events and SRC projects";
                default: return "Anything else the SRC should know about";
            }
        }
    }

    /// <summary>Where a report goes: a unit or an SRC portfolio (the department that should deal with it).</summary>
    public class Route
    {
        public string Unit { get; set; }
        public string Position { get; set; }

        /// <summary>A note added to the case history (e.g. who will assign it).</summary>
        public string Note { get; set; }

        public string Name
        {
            get { return Unit ?? ("SRC " + Position); }
        }
    }

    /// <summary>
    /// Decides where each report goes and who can see and assign it.
    ///
    /// SRC (student issues): every issue goes to the SRC President, who assigns it to a person in the
    /// right portfolio. The portfolio is suggested automatically from the type of issue.
    ///
    /// University units (safety incidents): every incident goes to ONE Safety &amp; Support coordinator, who
    /// assigns it to a staff member in the right unit. The unit is suggested automatically.
    ///
    /// Staff and SRC officers handle the cases given to them. SOS requests go straight to every Protection
    /// Services officer as well, because they are emergencies.
    /// </summary>
    public static class Routing
    {
        private static readonly Dictionary<string, string> SafetyToUnit = new Dictionary<string, string>
        {
            { IncidentTypes.Gbv, Units.Gbv },
            { IncidentTypes.SexualHarassment, Units.Gbv },
            { IncidentTypes.Theft, Units.Protection },
            { IncidentTypes.Assault, Units.Protection },
            { IncidentTypes.Vandalism, Units.Protection },
            { IncidentTypes.Suspicious, Units.Protection },
            { IncidentTypes.Sos, Units.Protection },
            { IncidentTypes.Bullying, Units.Counselling },
            { IncidentTypes.Distress, Units.Counselling },
            { IncidentTypes.HivStigma, Units.Hiv },
            { IncidentTypes.DisabilityAccess, Units.Disability },
            { IncidentTypes.Medical, Units.Health }
        };

        private static readonly Dictionary<string, string> IssueToPosition = new Dictionary<string, string>
        {
            { IssueCategories.Academics, SrcPositions.Academic },
            { IssueCategories.Funding, SrcPositions.StudentServices },
            { IssueCategories.Residence, SrcPositions.Residence },
            { IssueCategories.Gender, SrcPositions.Gender },
            { IssueCategories.Legal, SrcPositions.Legal },
            { IssueCategories.Services, SrcPositions.StudentServices },
            { IssueCategories.Sport, SrcPositions.Sports },
            { IssueCategories.Events, SrcPositions.Projects },
            { IssueCategories.Other, SrcPositions.SecretaryGeneral }
        };

        /// <summary>The department suggested for a type of report.</summary>
        public static Route For(string type)
        {
            string unit;
            if (SafetyToUnit.TryGetValue(type ?? "", out unit)) return new Route { Unit = unit };
            string position;
            if (IssueToPosition.TryGetValue(type ?? "", out position)) return new Route { Position = position };
            return new Route { Unit = Units.Protection }; // "Other" safety incidents and anything unknown
        }

        /// <summary>The suggested department, plus a note on who assigns it.</summary>
        public static Route For(string type, User reporter)
        {
            Route route = For(type);
            route.Note = route.Position != null
                ? "Waiting for the SRC President to assign it (suggested: " + route.Position + ")."
                : "Waiting for the Safety & Support coordinator to assign it (suggested: " + route.Unit + ").";
            if (reporter != null && reporter.Role == Roles.Src && route.Position != null && SrcPositions.IsSenior(reporter.Position))
            {
                route.Note = "Reported by the " + (string.IsNullOrEmpty(reporter.Position) ? "SRC" : reporter.Position) +
                             ", so another senior SRC member assigns it (suggested: " + route.Position + ").";
            }
            return route;
        }

        /// <summary>A Staff member's unit. The coordinator belongs to the Safety &amp; Support Office;
        /// accounts made before units existed count as Protection Services.</summary>
        public static string UnitOf(User user)
        {
            if (user != null && user.IsCoordinator) return Units.Office;
            return user == null || string.IsNullOrEmpty(user.Unit) ? Units.Protection : user.Unit;
        }

        /// <summary>SRC President / Deputy: receive every student issue and assign it. They never see unit cases.</summary>
        public static bool SeesEverything(User user)
        {
            return user != null && user.Role == Roles.Src && SrcPositions.IsSenior(user.Position);
        }

        /// <summary>The Safety &amp; Support coordinator: receives every safety incident and assigns it.</summary>
        public static bool IsCoordinator(User user)
        {
            return user != null && user.Role == Roles.Staff && user.IsCoordinator;
        }

        /// <summary>The person who hands out work on this user's side (President / coordinator).</summary>
        public static bool IsAssigner(User user)
        {
            return SeesEverything(user) || IsCoordinator(user);
        }

        /// <summary>SRC members manage SRC accounts; the coordinator manages university staff.</summary>
        public static bool CanManageUsers(User user)
        {
            return user != null && (user.Role == Roles.Src || IsCoordinator(user));
        }

        /// <summary>"SRC", "Units" for university staff, or null for students.</summary>
        public static string SideOf(User user)
        {
            if (user == null) return null;
            if (user.Role == Roles.Src) return "SRC";
            if (user.Role == Roles.Staff) return "Units";
            return null;
        }

        /// <summary>
        /// Whether a manager may see and change this account:
        ///   SRC members: students and SRC members (never university staff);
        ///   the coordinator: university staff and people asking to join a unit.
        /// </summary>
        public static bool ManagesUser(User manager, User user)
        {
            if (manager == null || user == null) return false;
            if (manager.Role == Roles.Src)
            {
                return user.Role != Roles.Staff && user.RequestedRole != Roles.Staff;
            }
            if (IsCoordinator(manager))
            {
                return user.Role == Roles.Staff || user.RequestedRole == Roles.Staff;
            }
            return false;
        }

        /// <summary>
        /// Who hands out the work: the SRC President / Deputy for student issues, the coordinator for unit cases.
        /// Staff and SRC officers don't assign cases to themselves.
        /// </summary>
        public static bool CanAssign(User user, Incident incident)
        {
            if (user == null || incident == null) return false;
            return IsSrcCase(incident) ? SeesEverything(user) : IsCoordinator(user);
        }

        /// <summary>True for a case handled by the SRC (a student issue), false for a unit case.</summary>
        public static bool IsSrcCase(Incident incident)
        {
            return incident != null && string.IsNullOrEmpty(incident.HandlerUnit) && !string.IsNullOrEmpty(incident.HandlerPosition);
        }

        /// <summary>
        /// True if the case is this user's to handle (or assign). Units only see unit cases and the SRC only
        /// sees student issues. Nobody sees their own report here; they follow it on My Reports like any student.
        /// </summary>
        public static bool IsVisibleTo(Incident incident, User user)
        {
            if (user == null || incident == null) return false;
            if (incident.ReporterUserId != null && incident.ReporterUserId == user.UserId) return false;

            if (user.Role == Roles.Staff)
            {
                if (IsSrcCase(incident)) return false;
                if (IsCoordinator(user)) return true;
                if (incident.AssignedTo == user.UserId) return true;
                // Given to the whole unit (not one person): everyone in that unit sees it.
                if (incident.SentToDepartment && incident.AssignedTo == null && incident.HandlerUnit == UnitOf(user)) return true;
                // SOS requests are emergencies: every Protection Services officer sees them straight away.
                return incident.IsSos && UnitOf(user) == Units.Protection;
            }
            if (user.Role == Roles.Src)
            {
                if (!IsSrcCase(incident)) return false;
                if (SeesEverything(user) || incident.AssignedTo == user.UserId) return true;
                return incident.SentToDepartment && incident.AssignedTo == null && incident.HandlerPosition == user.Position;
            }
            return false;
        }

        /// <summary>True if this user is the one working on the case (given to them, or to their whole department).</summary>
        public static bool IsWorkingOn(User user, Incident incident)
        {
            if (user == null || incident == null) return false;
            if (incident.AssignedTo == user.UserId) return true;
            if (!incident.SentToDepartment || incident.AssignedTo != null) return false;
            return IsSrcCase(incident) ? incident.HandlerPosition == user.Position
                                       : user.Role == Roles.Staff && !user.IsCoordinator && incident.HandlerUnit == UnitOf(user);
        }

        /// <summary>The departments a case can be assigned to: SRC portfolios (not the President / Deputy) or units.</summary>
        public static string[] DepartmentsFor(Incident incident)
        {
            if (!IsSrcCase(incident)) return Units.All;
            List<string> portfolios = new List<string>();
            foreach (string position in SrcPositions.All)
            {
                if (!SrcPositions.IsSenior(position)) portfolios.Add(position);
            }
            return portfolios.ToArray();
        }

        /// <summary>True if the user works in this department (an SRC portfolio or a unit).</summary>
        public static bool InDepartment(User user, string department, bool srcCase)
        {
            if (user == null) return false;
            return srcCase ? user.Role == Roles.Src && user.Position == department
                           : user.Role == Roles.Staff && !user.IsCoordinator && UnitOf(user) == department;
        }

        /// <summary>"SRC Academic Affairs Officer" or "Protection Services".</summary>
        public static string HandlerName(Incident incident)
        {
            if (!string.IsNullOrEmpty(incident.HandlerUnit)) return incident.HandlerUnit;
            if (!string.IsNullOrEmpty(incident.HandlerPosition)) return "SRC " + incident.HandlerPosition;
            return "Not routed yet";
        }

        /// <summary>"SRC President" / "Protection Services" / "Safety &amp; Support coordinator" / "Student".</summary>
        public static string TitleOf(User user)
        {
            if (user == null) return "";
            if (user.Role == Roles.Src) return string.IsNullOrEmpty(user.Position) ? "SRC member" : "SRC " + user.Position;
            if (user.Role == Roles.Staff) return user.IsCoordinator ? "Safety & Support coordinator" : UnitOf(user);
            return "Student";
        }
    }
}
