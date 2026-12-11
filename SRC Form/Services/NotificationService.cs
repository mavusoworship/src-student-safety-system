using System;
using System.Collections.Generic;
using MongoDB.Driver;
using SRC_Form.Data;
using SRC_Form.Models;

namespace SRC_Form.Services
{
    /// <summary>
    /// The bell in the header. Notifications are created when something happens (a report is updated,
    /// an alert is posted, an SOS comes in...) and are either for one user or for an audience.
    /// A user's unread ones are those created after they last opened the bell.
    /// </summary>
    public static class NotificationService
    {
        public static void ToUser(string userId, string text, string pageKey, string argument, string createdBy, bool urgent = false)
        {
            if (string.IsNullOrEmpty(userId) || userId == createdBy) return;
            Save(new Notification
            {
                UserId = userId,
                Text = text,
                PageKey = pageKey,
                Argument = argument,
                CreatedBy = createdBy,
                Urgent = urgent
            });
        }

        public static void ToAudience(string audience, string text, string pageKey, string argument, string createdBy, bool urgent)
        {
            Save(new Notification
            {
                Audience = audience,
                Text = text,
                PageKey = pageKey,
                Argument = argument,
                CreatedBy = createdBy,
                Urgent = urgent
            });
        }

        // A notification failing must never stop the real action (saving a report, posting an alert...).
        private static void Save(Notification notification)
        {
            try
            {
                notification.NotificationId = Db.NextId("NTF");
                notification.CreatedAt = DateTime.Now;
                Db.Notifications.InsertOne(notification);
            }
            catch (Exception)
            {
                // Ignored on purpose.
            }
        }

        private static FilterDefinition<Notification> ForUser(User user)
        {
            FilterDefinitionBuilder<Notification> f = Builders<Notification>.Filter;
            return f.And(
                f.Or(f.Eq(n => n.UserId, user.UserId), f.In(n => n.Audience, Audiences.For(user.Role))),
                f.Ne(n => n.CreatedBy, user.UserId),
                f.Gte(n => n.CreatedAt, user.CreatedAt));
        }

        /// <summary>The newest notifications for this user.</summary>
        public static List<Notification> GetFor(User user, int count)
        {
            return Db.Notifications.Find(ForUser(user))
                .SortByDescending(n => n.CreatedAt)
                .Limit(count)
                .ToList();
        }

        public static DateTime SeenAt(User user)
        {
            return user.NotificationsSeenAt ?? user.CreatedAt;
        }

        public static long CountUnread(User user)
        {
            FilterDefinitionBuilder<Notification> f = Builders<Notification>.Filter;
            return Db.Notifications.CountDocuments(f.And(ForUser(user), f.Gt(n => n.CreatedAt, SeenAt(user))));
        }

        /// <summary>Urgent notifications (SOS) for this user created after the given time.</summary>
        public static List<Notification> GetUrgentSince(User user, DateTime since)
        {
            FilterDefinitionBuilder<Notification> f = Builders<Notification>.Filter;
            return Db.Notifications.Find(f.And(ForUser(user), f.Eq(n => n.Urgent, true), f.Gt(n => n.CreatedAt, since)))
                .SortBy(n => n.CreatedAt)
                .ToList();
        }

        /// <summary>Marks everything as read (called when the bell is opened).</summary>
        public static void MarkAllSeen(User user)
        {
            DateTime now = DateTime.Now;
            user.NotificationsSeenAt = now;
            Db.Users.UpdateOne(u => u.UserId == user.UserId,
                Builders<User>.Update.Set(u => u.NotificationsSeenAt, (DateTime?)now));
        }
    }
}
