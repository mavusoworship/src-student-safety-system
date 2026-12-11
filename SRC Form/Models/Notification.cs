using System;
using MongoDB.Bson.Serialization.Attributes;

namespace SRC_Form.Models
{
    /// <summary>
    /// A notification shown under the bell in the header. Stored in the "notifications" collection.
    /// It is either for one user (UserId) or for everyone in an audience (Audience, see Audiences).
    /// </summary>
    [BsonIgnoreExtraElements]
    public class Notification
    {
        [BsonId]
        public string NotificationId { get; set; }

        /// <summary>The one user it's for, or null when it's for an audience.</summary>
        public string UserId { get; set; }

        /// <summary>"all", "responders" (Staff + SRC) or "src"; null when it's for one user.</summary>
        public string Audience { get; set; }

        public string Text { get; set; }

        /// <summary>True for urgent items (SOS); shown in red.</summary>
        public bool Urgent { get; set; }

        /// <summary>Page to open when clicked (a ShellForm key) and its optional argument, e.g. an incident ID.</summary>
        public string PageKey { get; set; }
        public string Argument { get; set; }

        /// <summary>Who caused it (not shown their own notifications).</summary>
        public string CreatedBy { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Local)]
        public DateTime CreatedAt { get; set; }
    }
}
