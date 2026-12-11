using System;
using System.Collections.Generic;
using MongoDB.Driver;
using SRC_Form.Data;
using SRC_Form.Models;

namespace SRC_Form.Services
{
    public static class AlertService
    {
        public static Alert Post(string category, string content, DateTime datePosted, string srcUserId, bool urgent)
        {
            Alert alert = new Alert
            {
                AlertId = Db.NextId("ALT"),
                SrcUserId = srcUserId,
                Category = category,
                Content = content,
                DatePosted = datePosted,
                IsUrgent = urgent,
                Pinned = urgent
            };
            Db.Alerts.InsertOne(alert);

            string text = content.Replace("\r", " ").Replace("\n", " ");
            if (text.Length > 70) text = text.Substring(0, 70) + "...";
            NotificationService.ToAudience(Audiences.Everyone, (urgent ? "URGENT " : "") + category + " alert: " + text,
                PageKeys.Alerts, null, srcUserId, false);
            AuditService.Log(AuditActions.PostedAlert, alert.AlertId, (urgent ? "Urgent, " : "") + category);
            return alert;
        }

        /// <summary>Urgent alerts still pinned to the top of everyone's dashboard, newest first.</summary>
        public static List<Alert> GetPinned()
        {
            return Db.Alerts.Find(a => a.Pinned).SortByDescending(a => a.DatePosted).ToList();
        }

        public static void Unpin(string alertId)
        {
            Db.Alerts.UpdateOne(a => a.AlertId == alertId, Builders<Alert>.Update.Set(a => a.Pinned, false));
            AuditService.Log(AuditActions.UnpinnedAlert, alertId, null);
        }

        /// <summary>All alerts, newest first.</summary>
        /// <summary>All alerts: pinned urgent ones first, then newest first.</summary>
        public static List<Alert> GetAll()
        {
            return Db.Alerts.Find(Builders<Alert>.Filter.Empty)
                .SortByDescending(a => a.Pinned)
                .ThenByDescending(a => a.DatePosted)
                .ToList();
        }

        /// <summary>The newest alerts, for the dashboard.</summary>
        public static List<Alert> GetRecent(int count)
        {
            return Db.Alerts.Find(Builders<Alert>.Filter.Empty)
                .SortByDescending(a => a.DatePosted)
                .Limit(count)
                .ToList();
        }

        public static void Delete(string alertId)
        {
            Db.Alerts.DeleteOne(a => a.AlertId == alertId);
            AuditService.Log(AuditActions.DeletedAlert, alertId, null);
        }
    }
}
