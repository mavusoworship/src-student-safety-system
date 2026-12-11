using System;
using System.Collections.Generic;
using MongoDB.Driver;
using SRC_Form.Data;
using SRC_Form.Models;

namespace SRC_Form.Services
{
    /// <summary>Writes and reads the audit log. Logging never stops the real action if it fails.</summary>
    public static class AuditService
    {
        public static void Log(string action, string target, string details)
        {
            try
            {
                User user = Session.CurrentUser;
                Db.AuditLog.InsertOne(new AuditEntry
                {
                    AuditId = Db.NextId("AUD"),
                    At = DateTime.Now,
                    UserId = user == null ? null : user.UserId,
                    UserName = user == null ? "(system)" : user.FullName,
                    Action = action,
                    Target = target,
                    Details = details,
                    Side = Routing.SideOf(user)
                });
            }
            catch (Exception)
            {
                // Ignored on purpose.
            }
        }

        /// <summary>The log for this user's side only: the SRC sees SRC actions, a unit head sees their unit's.</summary>
        public static List<AuditEntry> GetRecentFor(User user, int count)
        {
            string side = Routing.SideOf(user);
            List<AuditEntry> mine = new List<AuditEntry>();
            foreach (AuditEntry entry in GetRecent(count * 3))
            {
                // Entries from before sides were recorded are shown to the SRC.
                string entrySide = entry.Side ?? "SRC";
                if (entrySide == side) mine.Add(entry);
                if (mine.Count >= count) break;
            }
            return mine;
        }

        public static List<AuditEntry> GetRecent(int count)
        {
            return Db.AuditLog.Find(Builders<AuditEntry>.Filter.Empty)
                .SortByDescending(a => a.At)
                .Limit(count)
                .ToList();
        }
    }
}
