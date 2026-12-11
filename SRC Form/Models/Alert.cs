using System;
using MongoDB.Bson.Serialization.Attributes;

namespace SRC_Form.Models
{
    /// <summary>An alert or notice posted by the SRC. Stored in the "alerts" collection.</summary>
    [BsonIgnoreExtraElements]
    public class Alert
    {
        /// <summary>Alert ID, e.g. ALT-00007.</summary>
        [BsonId]
        public string AlertId { get; set; }

        /// <summary>User ID of the SRC member who posted it.</summary>
        public string SrcUserId { get; set; }

        public string Category { get; set; }
        public string Content { get; set; }

        /// <summary>Urgent alerts are shown in red and pinned to the top of every dashboard while Pinned is true.</summary>
        public bool IsUrgent { get; set; }
        public bool Pinned { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Local)]
        public DateTime DatePosted { get; set; }
    }
}
