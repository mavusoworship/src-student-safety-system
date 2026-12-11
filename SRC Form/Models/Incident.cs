using System;
using MongoDB.Bson.Serialization.Attributes;

namespace SRC_Form.Models
{
    /// <summary>An incident reported by a student. Stored in the "incidents" collection.</summary>
    [BsonIgnoreExtraElements]
    public class Incident
    {
        /// <summary>Reference number shown to the reporter, e.g. INC-00012.</summary>
        [BsonId]
        public string IncidentId { get; set; }

        /// <summary>Safety incident type, or the student-issue category (see ReportKinds).</summary>
        public string IncidentType { get; set; }

        /// <summary>"Safety incident" or "Student issue". Older reports (null) are safety incidents.</summary>
        public string Kind { get; set; }

        /// <summary>The unit handling it (safety incidents), or null.</summary>
        public string HandlerUnit { get; set; }

        /// <summary>The SRC position handling it (student issues and SRC members' reports), or null.</summary>
        public string HandlerPosition { get; set; }

        /// <summary>
        /// True when the President / coordinator gave the case to a whole department rather than one person
        /// (e.g. nobody works there yet). Everyone in that department then sees it.
        /// </summary>
        public bool SentToDepartment { get; set; }

        /// <summary>True once an overdue case has been passed up to the SRC President.</summary>
        public bool PassedUp { get; set; }

        [BsonIgnore]
        public bool IsStudentIssue
        {
            get { return Kind == ReportKinds.Issue; }
        }
        public string Description { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Local)]
        public DateTime IncidentDate { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Local)]
        public DateTime ReportedAt { get; set; }

        public bool IsAnonymous { get; set; }

        /// <summary>The reporter's user ID, or null for anonymous reports (we do not keep it at all).</summary>
        public string ReporterUserId { get; set; }

        public string Status { get; set; }

        /// <summary>Campus area where it happened (see IncidentLocations), e.g. "Library".</summary>
        public string Location { get; set; }

        /// <summary>True for an SOS help request sent with the dashboard's SOS button.</summary>
        public bool IsSos { get; set; }

        /// <summary>
        /// Secret code given only to the reporter of an anonymous report (e.g. "K7P-4QX").
        /// Together with the reference number it lets them follow up without revealing who they are.
        /// </summary>
        public string TrackingCode { get; set; }

        /// <summary>User ID of the Staff/SRC member handling it, or null if nobody has taken it yet.</summary>
        public string AssignedTo { get; set; }
        public string AssignedToName { get; set; }

        /// <summary>When anything last happened on it (reported, updated, escalated, assigned).</summary>
        [BsonDateTimeOptions(Kind = DateTimeKind.Local)]
        public DateTime? LastUpdatedAt { get; set; }

        /// <summary>When it was first marked Solved or Closed (for "time to resolve").</summary>
        [BsonDateTimeOptions(Kind = DateTimeKind.Local)]
        public DateTime? ResolvedAt { get; set; }

        /// <summary>Hours without any update after which an open case counts as overdue.</summary>
        public const int OverdueHours = 24;

        [BsonIgnore]
        public bool IsFinished
        {
            get { return Status == IncidentStatus.Solved || Status == IncidentStatus.Closed; }
        }

        [BsonIgnore]
        public DateTime LastActivity
        {
            get
            {
                DateTime last = ReportedAt;
                if (LastUpdatedAt.HasValue && LastUpdatedAt.Value > last) last = LastUpdatedAt.Value;
                if (EscalatedAt.HasValue && EscalatedAt.Value > last) last = EscalatedAt.Value;
                return last;
            }
        }

        /// <summary>Open, In Progress or Escalated with no update for OverdueHours or more.</summary>
        [BsonIgnore]
        public bool IsOverdue
        {
            get { return !IsFinished && (DateTime.Now - LastActivity).TotalHours >= OverdueHours; }
        }

        /// <summary>"3 h", "2 days" since the last update.</summary>
        [BsonIgnore]
        public string WaitingText
        {
            get
            {
                TimeSpan waited = DateTime.Now - LastActivity;
                if (waited.TotalHours < 1) return "< 1 h";
                if (waited.TotalHours < 48) return (int)waited.TotalHours + " h";
                return (int)waited.TotalDays + " days";
            }
        }

        public bool IsEscalated { get; set; }
        public string EscalatedBy { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Local)]
        public DateTime? EscalatedAt { get; set; }

        /// <summary>Text used in drop-down lists.</summary>
        public override string ToString()
        {
            return IncidentId + "  |  " + IncidentType + "  |  " + Status;
        }
    }
}
