using System;
using MongoDB.Bson.Serialization.Attributes;

namespace SRC_Form.Models
{
    /// <summary>
    /// One chat message between a student and the SRC/Staff. Stored in the "messages" collection.
    /// Messages belong to a thread: a report's thread (ThreadId = the incident ID) or a direct
    /// thread with one student (ThreadId = "DM-" + their user ID).
    /// </summary>
    [BsonIgnoreExtraElements]
    public class Message
    {
        [BsonId]
        public string MessageId { get; set; }

        public string ThreadId { get; set; }

        /// <summary>The report this conversation is about, or null for a direct message thread.</summary>
        public string IncidentId { get; set; }

        /// <summary>The student in the conversation, or null when it's an anonymous report.</summary>
        public string StudentUserId { get; set; }

        /// <summary>True when the student wrote it; false when SRC or Staff did.</summary>
        public bool FromStudent { get; set; }

        /// <summary>Who wrote it (null for an anonymous student).</summary>
        public string SenderUserId { get; set; }

        /// <summary>Name shown on the message, e.g. "SRC Admin (SRC member)" or "Anonymous reporter".</summary>
        public string SenderName { get; set; }

        public string Text { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Local)]
        public DateTime SentAt { get; set; }

        public bool ReadByStudent { get; set; }
        public bool ReadByResponders { get; set; }
    }

    /// <summary>A conversation as shown in the Messages list (not stored; built from the messages).</summary>
    public class MessageThread
    {
        public string ThreadId { get; set; }
        public string IncidentId { get; set; }
        public string StudentUserId { get; set; }
        public string Title { get; set; }
        public string Subtitle { get; set; }
        public string LastText { get; set; }
        public DateTime LastAt { get; set; }
        public int Unread { get; set; }

        public bool IsAnonymous
        {
            get { return IncidentId != null && StudentUserId == null; }
        }

        public static string DirectThreadId(string studentUserId)
        {
            return "DM-" + studentUserId;
        }
    }
}
