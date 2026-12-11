using System;
using MongoDB.Driver;
using SRC_Form.Data;
using SRC_Form.Models;

namespace SRC_Form.Services
{
    /// <summary>POPIA consent records. Every user must consent before using the system.</summary>
    public static class ConsentService
    {
        public static string BuildConsentText(User user)
        {
            return "I, " + user.FullName + ", with user/student number " + user.UserId +
                   ", agree to share my personal information with the University of Fort Hare SRC " +
                   "for the SRC Student Safety Management System.\n\n" +
                   "I understand that, in line with the Protection of Personal Information Act (POPIA), " +
                   "my information will only be used to handle safety incidents and to communicate with me, " +
                   "and that I may withdraw this consent at any time.";
        }

        public static Consent Get(string userId)
        {
            return Db.Consents.Find(c => c.UserId == userId).FirstOrDefault();
        }

        public static bool HasConsented(string userId)
        {
            Consent consent = Get(userId);
            return consent != null && consent.Agreed;
        }

        public static Consent Give(User user)
        {
            Consent existing = Get(user.UserId);
            if (existing != null && existing.Agreed) return existing;

            Consent consent = new Consent
            {
                ComplianceId = Db.NextId("POP"),
                UserId = user.UserId,
                ConsentText = BuildConsentText(user),
                Agreed = true,
                ConsentDate = DateTime.Now
            };

            // Replace any old (withdrawn) record so there is only ever one per user.
            Db.Consents.DeleteMany(c => c.UserId == user.UserId);
            Db.Consents.InsertOne(consent);
            return consent;
        }

        public static void Withdraw(string userId)
        {
            Db.Consents.DeleteMany(c => c.UserId == userId);
            AuditService.Log(AuditActions.WithdrewConsent, userId, null);
        }
    }
}
