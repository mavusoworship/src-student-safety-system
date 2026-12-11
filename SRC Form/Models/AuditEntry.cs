using System;
using MongoDB.Bson.Serialization.Attributes;

namespace SRC_Form.Models
{
    /// <summary>
    /// One line in the audit log: who did what, to which record, and when (POPIA accountability).
    /// Stored in the "auditLog" collection. Entries are only ever added, never changed.
    /// </summary>
    [BsonIgnoreExtraElements]
    public class AuditEntry
    {
        [BsonId]
        public string AuditId { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Local)]
        public DateTime At { get; set; }

        public string UserId { get; set; }
        public string UserName { get; set; }

        /// <summary>Short action name, see AuditActions.</summary>
        public string Action { get; set; }

        /// <summary>What it was done to, e.g. "INC-00004" or a user ID.</summary>
        public string Target { get; set; }

        public string Details { get; set; }

        /// <summary>"SRC" or the unit name of the person who did it, so each side only sees its own log.</summary>
        public string Side { get; set; }
    }

    public static class AuditActions
    {
        public const string ViewedIncident = "Viewed incident";
        public const string UpdatedStatus = "Updated status";
        public const string Escalated = "Escalated";
        public const string Assigned = "Assigned";
        public const string Forwarded = "Passed on";
        public const string HandedBack = "Handed back";
        public const string SentMessage = "Sent message";
        public const string PostedAlert = "Posted alert";
        public const string DeletedAlert = "Deleted alert";
        public const string UnpinnedAlert = "Unpinned alert";
        public const string ApprovedAccess = "Approved access";
        public const string DeclinedAccess = "Declined access";
        public const string ChangedRole = "Changed role";
        public const string ResetPassword = "Reset password";
        public const string Exported = "Exported data";
        public const string WithdrewConsent = "Withdrew consent";
        public const string LoggedIn = "Logged in";

        public static readonly string[] All =
        {
            LoggedIn, ViewedIncident, UpdatedStatus, Escalated, Assigned, SentMessage, PostedAlert, DeletedAlert,
            UnpinnedAlert, ApprovedAccess, DeclinedAccess, ChangedRole, ResetPassword, Exported, WithdrewConsent
        };
    }
}
