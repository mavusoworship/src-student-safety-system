using System;
using MongoDB.Bson.Serialization.Attributes;

namespace SRC_Form.Models
{
    /// <summary>A user's POPIA consent record. Stored in the "consents" collection.</summary>
    [BsonIgnoreExtraElements]
    public class Consent
    {
        /// <summary>Compliance ID, e.g. POP-00002.</summary>
        [BsonId]
        public string ComplianceId { get; set; }

        public string UserId { get; set; }

        /// <summary>The exact wording the user agreed to.</summary>
        public string ConsentText { get; set; }

        public bool Agreed { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Local)]
        public DateTime ConsentDate { get; set; }
    }
}
