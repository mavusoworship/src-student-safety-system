using System;
using MongoDB.Bson.Serialization.Attributes;

namespace SRC_Form.Models
{
    /// <summary>A registered user (student, staff member or SRC member). Stored in the "users" collection.</summary>
    [BsonIgnoreExtraElements]
    public class User
    {
        /// <summary>Student/staff number. Used to log in and is the document's _id, so it is unique.</summary>
        [BsonId]
        public string UserId { get; set; }

        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Email { get; set; }
        public string PhoneNumber { get; set; }

        /// <summary>PBKDF2 hash of the password. The plain password is never stored.</summary>
        public string PasswordHash { get; set; }

        public string Role { get; set; }

        /// <summary>SRC accounts: their portfolio, e.g. "Academic Affairs Officer" (see SrcPositions).</summary>
        public string Position { get; set; }

        /// <summary>Staff accounts: the unit they work in, e.g. "Protection Services" (see Units).</summary>
        public string Unit { get; set; }

        /// <summary>
        /// Staff accounts: true for the Safety &amp; Support coordinator. The coordinator receives every safety
        /// incident, assigns it to a staff member in the right unit, gets overdue cases and approves new staff.
        /// </summary>
        public bool IsCoordinator { get; set; }

        /// <summary>The unit someone asked to join when they requested Staff access.</summary>
        public string RequestedUnit { get; set; }

        /// <summary>True for the demo accounts created on first run (fake names and emails).</summary>
        public bool IsDemo { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Local)]
        public DateTime CreatedAt { get; set; }

        // ---- Requests for Staff / SRC access ---------------------------------------------
        // New accounts are always Students. Someone who asks for Staff or SRC access keeps the
        // Student role until an SRC member approves the request (Manage Users page).

        /// <summary>The role this user asked for and is waiting on ("Staff" or "SRC"), or null if nothing is pending.</summary>
        public string RequestedRole { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Local)]
        public DateTime? RequestedAt { get; set; }

        /// <summary>Outcome of the last request: "Approved" or "Declined" (null if never requested).</summary>
        public string RequestDecision { get; set; }

        /// <summary>The role that was asked for in the last decided request.</summary>
        public string DecidedRole { get; set; }

        /// <summary>User ID of the SRC member who approved or declined the request.</summary>
        public string DecidedBy { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Local)]
        public DateTime? DecidedAt { get; set; }

        /// <summary>Set when the user asked the SRC to reset a forgotten password.</summary>
        [BsonDateTimeOptions(Kind = DateTimeKind.Local)]
        public DateTime? PasswordResetRequestedAt { get; set; }

        /// <summary>True after an SRC member gave them a temporary password: they must choose a new one at login.</summary>
        public bool MustChangePassword { get; set; }

        /// <summary>When the user last opened their notifications; newer ones count as unread.</summary>
        [BsonDateTimeOptions(Kind = DateTimeKind.Local)]
        public DateTime? NotificationsSeenAt { get; set; }

        [BsonIgnore]
        public bool HasPendingRequest
        {
            get { return !string.IsNullOrEmpty(RequestedRole); }
        }

        [BsonIgnore]
        public string FullName
        {
            get { return (FirstName + " " + LastName).Trim(); }
        }
    }
}
