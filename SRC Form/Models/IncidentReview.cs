using System;
using MongoDB.Bson.Serialization.Attributes;

namespace SRC_Form.Models
{
    /// <summary>
    /// A status update / review note added to an incident by SRC or staff (Incident Management Module).
    /// Stored in the "incidentReviews" collection.
    /// </summary>
    [BsonIgnoreExtraElements]
    public class IncidentReview
    {
        /// <summary>Management ID, e.g. MGT-00003.</summary>
        [BsonId]
        public string ManagementId { get; set; }

        public string IncidentId { get; set; }

        /// <summary>User ID of the SRC member or staff member who made the update.</summary>
        public string ReviewerUserId { get; set; }

        public string Status { get; set; }
        public string Notes { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Local)]
        public DateTime ReviewedAt { get; set; }
    }
}
