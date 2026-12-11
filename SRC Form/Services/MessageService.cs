using System;
using System.Collections.Generic;
using System.Linq;
using MongoDB.Driver;
using SRC_Form.Data;
using SRC_Form.Models;

namespace SRC_Form.Services
{
    /// <summary>
    /// Chat between students and the SRC/Staff: one conversation per report (anonymous ones too) and
    /// direct conversations with a student. Sending a message notifies the other side under the bell.
    /// </summary>
    public static class MessageService
    {
        public const int MaxLength = 1000;

        /// <summary>
        /// Sends a message. sender is null for an anonymous reporter.
        /// Returns null on success, otherwise a message to show.
        /// </summary>
        public static string Send(MessageThread thread, bool fromStudent, User sender, string text)
        {
            text = (text ?? "").Trim();
            if (text.Length == 0) return "Please type a message.";
            if (text.Length > MaxLength) return "Messages can be at most " + MaxLength + " characters.";

            Message message = new Message
            {
                MessageId = Db.NextId("MSG"),
                ThreadId = thread.ThreadId,
                IncidentId = thread.IncidentId,
                StudentUserId = thread.StudentUserId,
                FromStudent = fromStudent,
                SenderUserId = sender == null ? null : sender.UserId,
                SenderName = sender == null
                    ? "Anonymous reporter"
                    : sender.FullName + (fromStudent ? "" : " (" + Routing.TitleOf(sender) + ")"),
                Text = text,
                SentAt = DateTime.Now,
                ReadByStudent = fromStudent,
                ReadByResponders = !fromStudent
            };
            Db.Messages.InsertOne(message);
            if (sender != null) AuditService.Log(AuditActions.SentMessage, thread.ThreadId, null);

            string preview = text.Replace("\r", " ").Replace("\n", " ");
            if (preview.Length > 60) preview = preview.Substring(0, 60) + "...";
            string about = thread.IncidentId != null ? " about " + thread.IncidentId : "";

            if (fromStudent)
            {
                string who = sender == null ? "Anonymous reporter" : sender.FullName;
                string note = who + " sent a message" + about + ": " + preview;
                string from = sender == null ? null : sender.UserId;
                Incident incident = thread.IncidentId == null ? null : IncidentService.Get(thread.IncidentId);
                if (incident == null)
                {
                    // A direct message to the SRC office.
                    NotificationService.ToAudience(Audiences.SrcOnly, note, PageKeys.Messages, thread.ThreadId, from, false);
                }
                else
                {
                    // Only the people handling the case (on its own side) are told.
                    List<User> told = IncidentService.PeopleOn(incident);
                    if (Routing.IsSrcCase(incident)) told.AddRange(UserService.GetSeniors());
                    HashSet<string> done = new HashSet<string>();
                    foreach (User person in told)
                    {
                        if (person.UserId == incident.ReporterUserId || !done.Add(person.UserId)) continue;
                        NotificationService.ToUser(person.UserId, note, PageKeys.Messages, thread.ThreadId, from);
                    }
                }
            }
            else if (thread.StudentUserId != null)
            {
                string fromWhom = sender == null ? "the SRC" : (sender.Role == Roles.Staff ? Routing.UnitOf(sender) : "the SRC");
                NotificationService.ToUser(thread.StudentUserId, "New message from " + fromWhom + about + ": " + preview,
                    PageKeys.Messages, thread.ThreadId, sender == null ? null : sender.UserId);
            }
            return null;
        }

        public static List<Message> GetThread(string threadId)
        {
            return Db.Messages.Find(m => m.ThreadId == threadId).SortBy(m => m.SentAt).ToList();
        }

        /// <summary>Marks the other side's messages in this thread as read by the viewer's side.</summary>
        public static void MarkRead(string threadId, bool viewerIsStudent)
        {
            if (viewerIsStudent)
            {
                Db.Messages.UpdateMany(m => m.ThreadId == threadId && !m.ReadByStudent,
                    Builders<Message>.Update.Set(m => m.ReadByStudent, true));
            }
            else
            {
                Db.Messages.UpdateMany(m => m.ThreadId == threadId && !m.ReadByResponders,
                    Builders<Message>.Update.Set(m => m.ReadByResponders, true));
            }
        }

        public static int CountUnreadInThread(string threadId, bool viewerIsStudent)
        {
            return viewerIsStudent
                ? (int)Db.Messages.CountDocuments(m => m.ThreadId == threadId && !m.ReadByStudent)
                : (int)Db.Messages.CountDocuments(m => m.ThreadId == threadId && !m.ReadByResponders);
        }

        /// <summary>Unread messages for this user: for students their own threads; for Staff/SRC all student messages.</summary>
        public static long CountUnread(User user)
        {
            if (Roles.CanManageIncidents(user.Role))
            {
                return Db.Messages.CountDocuments(m => m.FromStudent && !m.ReadByResponders);
            }
            string id = user.UserId;
            return Db.Messages.CountDocuments(m => m.StudentUserId == id && !m.ReadByStudent);
        }

        /// <summary>Conversations to show in the Messages list, newest first.</summary>
        public static List<MessageThread> GetThreadsFor(User user)
        {
            bool responder = Roles.CanManageIncidents(user.Role);
            List<Message> messages;
            if (responder)
            {
                messages = Db.Messages.Find(Builders<Message>.Filter.Empty).SortByDescending(m => m.SentAt).Limit(2000).ToList();
            }
            else
            {
                string id = user.UserId;
                messages = Db.Messages.Find(m => m.StudentUserId == id).SortByDescending(m => m.SentAt).ToList();
            }

            Dictionary<string, User> people = new Dictionary<string, User>();
            List<MessageThread> threads = new List<MessageThread>();
            foreach (IGrouping<string, Message> group in messages.GroupBy(m => m.ThreadId))
            {
                Message last = group.First(); // newest, because of the sort
                MessageThread thread = new MessageThread
                {
                    ThreadId = group.Key,
                    IncidentId = last.IncidentId,
                    StudentUserId = last.StudentUserId,
                    LastText = (last.FromStudent == !responder ? "You: " : "") + last.Text.Replace("\r", " ").Replace("\n", " "),
                    LastAt = last.SentAt,
                    Unread = responder
                        ? group.Count(m => m.FromStudent && !m.ReadByResponders)
                        : group.Count(m => !m.FromStudent && !m.ReadByStudent)
                };
                // Responders only see conversations on their own side: a unit sees its own cases,
                // the SRC sees its student issues and direct messages.
                if (responder && !CanSee(thread, user)) continue;
                Describe(thread, responder, people);
                threads.Add(thread);
            }
            return threads;
        }

        /// <summary>True if a responder may read this conversation (see GetThreadsFor).</summary>
        public static bool CanSee(MessageThread thread, User user)
        {
            if (thread.IncidentId == null) return user.Role == Roles.Src; // direct messages are with the SRC office
            Incident incident = IncidentService.Get(thread.IncidentId);
            return Routing.IsVisibleTo(incident, user);
        }

        /// <summary>A conversation for a report, even if nobody has written yet.</summary>
        public static MessageThread ThreadForIncident(Incident incident, bool forResponder)
        {
            MessageThread thread = new MessageThread
            {
                ThreadId = incident.IncidentId,
                IncidentId = incident.IncidentId,
                StudentUserId = incident.IsAnonymous ? null : incident.ReporterUserId
            };
            Describe(thread, forResponder, new Dictionary<string, User>());
            return thread;
        }

        /// <summary>A direct conversation with a student, even if nobody has written yet.</summary>
        public static MessageThread DirectThread(string studentUserId, bool forResponder)
        {
            MessageThread thread = new MessageThread
            {
                ThreadId = MessageThread.DirectThreadId(studentUserId),
                StudentUserId = studentUserId
            };
            Describe(thread, forResponder, new Dictionary<string, User>());
            return thread;
        }

        /// <summary>Works out a thread from its ID ("INC-00001" or "DM-&lt;user&gt;"), or null if it can't be found.</summary>
        public static MessageThread FindThread(string threadId, bool forResponder)
        {
            if (string.IsNullOrEmpty(threadId)) return null;
            if (threadId.StartsWith("DM-")) return DirectThread(threadId.Substring(3), forResponder);
            Incident incident = IncidentService.Get(threadId);
            return incident == null ? null : ThreadForIncident(incident, forResponder);
        }

        private static void Describe(MessageThread thread, bool forResponder, Dictionary<string, User> people)
        {
            User student = null;
            if (thread.StudentUserId != null)
            {
                if (!people.TryGetValue(thread.StudentUserId, out student))
                {
                    student = UserService.GetById(thread.StudentUserId);
                    people[thread.StudentUserId] = student;
                }
            }
            string name = student != null ? student.FullName + " (" + student.UserId + ")" : thread.StudentUserId;

            if (thread.IncidentId != null)
            {
                Incident incident = IncidentService.Get(thread.IncidentId);
                string type = incident != null ? incident.IncidentType : "Report";
                if (forResponder)
                {
                    thread.Title = (thread.StudentUserId == null ? "Anonymous reporter" : name);
                    thread.Subtitle = "About " + thread.IncidentId + " (" + type + ")";
                }
                else
                {
                    thread.Title = "Your report " + thread.IncidentId;
                    thread.Subtitle = type + " \u00B7 with " + (incident != null ? Routing.HandlerName(incident) : "the SRC");
                }
            }
            else
            {
                thread.Title = forResponder ? name : "SRC office";
                thread.Subtitle = forResponder ? "Direct message" : "Direct messages from the SRC";
            }
        }
    }
}
