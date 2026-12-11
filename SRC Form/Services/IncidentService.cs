using System;
using System.Collections.Generic;
using MongoDB.Driver;
using SRC_Form.Data;
using SRC_Form.Models;

namespace SRC_Form.Services
{
    public static class IncidentService
    {
        /// <summary>
        /// Saves a new incident report and returns it (with its reference number).
        /// Anonymous reports also get a secret tracking code, so only the reporter can follow them up.
        /// </summary>
        public static Incident Report(string incidentType, string description, DateTime incidentDate, string location,
            bool anonymous, string reporterUserId)
        {
            string kind = IssueCategories.Contains(incidentType) ? ReportKinds.Issue : ReportKinds.Safety;

            // Work out who handles it. The reporter is used for the "nobody handles their own report" rule
            // even when the report is anonymous, but for anonymous reports it is never stored.
            User reporter = UserService.GetById(reporterUserId);
            Route route = Routing.For(incidentType, reporter);

            Incident incident = new Incident
            {
                IncidentId = Db.NextId("INC"),
                IncidentType = incidentType,
                Kind = kind,
                HandlerUnit = route.Unit,
                HandlerPosition = route.Position,
                Description = description,
                IncidentDate = incidentDate.Date,
                Location = location,
                ReportedAt = DateTime.Now,
                IsAnonymous = anonymous,
                // For anonymous reports the reporter's identity is deliberately not stored.
                ReporterUserId = anonymous ? null : reporterUserId,
                TrackingCode = anonymous ? NewTrackingCode() : null,
                Status = IncidentStatus.Open,
                IsEscalated = false,
                LastUpdatedAt = DateTime.Now
            };

            Db.Incidents.InsertOne(incident);

            Db.IncidentReviews.InsertOne(new IncidentReview
            {
                ManagementId = Db.NextId("MGT"),
                IncidentId = incident.IncidentId,
                ReviewerUserId = "System",
                Status = IncidentStatus.Open,
                Notes = route.Note,
                ReviewedAt = incident.ReportedAt
            });

            NotifyHandlers(incident, "New " + incident.IncidentType + " " + (kind == ReportKinds.Issue ? "issue " : "report ") +
                                     incident.IncidentId + Where(incident.Location), anonymous ? null : reporterUserId);
            return incident;
        }

        /// <summary>The people who hand out work for this case: the SRC President / Deputy or the coordinator.</summary>
        public static List<User> AssignersFor(Incident incident)
        {
            return Routing.IsSrcCase(incident) ? UserService.GetSeniors() : UserService.GetCoordinators();
        }

        /// <summary>The people to tell about a case: whoever assigns it, plus whoever it is assigned to.</summary>
        public static List<User> PeopleOn(Incident incident)
        {
            List<User> people = AssignersFor(incident);
            if (incident.AssignedTo != null && !people.Exists(u => u.UserId == incident.AssignedTo))
            {
                User assignee = UserService.GetById(incident.AssignedTo);
                if (assignee != null) people.Add(assignee);
            }
            return people.FindAll(u => u.UserId != incident.ReporterUserId);
        }

        /// <summary>Open cases per person (user ID -> count), for showing workload when assigning.</summary>
        public static Dictionary<string, int> OpenCaseCounts()
        {
            Dictionary<string, int> counts = new Dictionary<string, int>();
            foreach (Incident incident in Db.Incidents.Find(i => i.AssignedTo != null &&
                                                                 i.Status != IncidentStatus.Solved && i.Status != IncidentStatus.Closed).ToList())
            {
                int count;
                counts.TryGetValue(incident.AssignedTo, out count);
                counts[incident.AssignedTo] = count + 1;
            }
            return counts;
        }

        /// <summary>Overdue open cases per person (user ID -> count).</summary>
        public static Dictionary<string, int> OverdueCaseCounts()
        {
            Dictionary<string, int> counts = new Dictionary<string, int>();
            foreach (Incident incident in Db.Incidents.Find(i => i.AssignedTo != null &&
                                                                 i.Status != IncidentStatus.Solved && i.Status != IncidentStatus.Closed).ToList())
            {
                if (!incident.IsOverdue) continue;
                int count;
                counts.TryGetValue(incident.AssignedTo, out count);
                counts[incident.AssignedTo] = count + 1;
            }
            return counts;
        }

        /// <summary>
        /// The person working on a case gives it back (e.g. it belongs to another department). It becomes
        /// unassigned and the President / coordinator is told so they can give it to someone else.
        /// </summary>
        public static void HandBack(string incidentId, string reason, User by)
        {
            Incident incident = Get(incidentId);
            if (incident == null) return;
            DateTime now = DateTime.Now;
            Db.Incidents.UpdateOne(i => i.IncidentId == incidentId, Builders<Incident>.Update
                .Set(i => i.AssignedTo, (string)null)
                .Set(i => i.AssignedToName, (string)null)
                .Set(i => i.SentToDepartment, false)
                .Set(i => i.LastUpdatedAt, (DateTime?)now));
            string notes = by.FullName + " handed it back" + (string.IsNullOrWhiteSpace(reason) ? "." : ": " + reason.Trim());
            Db.IncidentReviews.InsertOne(new IncidentReview
            {
                ManagementId = Db.NextId("MGT"),
                IncidentId = incidentId,
                ReviewerUserId = by.UserId,
                Status = incident.Status,
                Notes = notes,
                ReviewedAt = now
            });
            AuditService.Log(AuditActions.HandedBack, incidentId, reason);
            foreach (User assigner in AssignersFor(incident))
            {
                if (assigner.UserId == incident.ReporterUserId) continue;
                NotificationService.ToUser(assigner.UserId, incidentId + " was handed back by " + by.FullName + " and needs assigning",
                    PageKeys.Incidents, incidentId, by.UserId);
            }
        }

        /// <summary>Sends a notification to the people on this case (see PeopleOn).</summary>
        private static void NotifyHandlers(Incident incident, string text, string fromUserId)
        {
            foreach (User person in PeopleOn(incident))
            {
                NotificationService.ToUser(person.UserId, text, PageKeys.Incidents, incident.IncidentId, fromUserId);
            }
        }

        /// <summary>The cases this user handles or oversees (see Routing.IsVisibleTo), newest first.</summary>
        public static List<Incident> GetVisibleTo(User user)
        {
            List<Incident> visible = new List<Incident>();
            foreach (Incident incident in GetAll())
            {
                if (Routing.IsVisibleTo(incident, user)) visible.Add(incident);
            }
            return visible;
        }

        /// <summary>
        /// Passes a case to another unit or SRC officer (e.g. it was sent to the wrong place).
        /// The case loses its assignee, the new handlers are notified and it is recorded in the history and audit log.
        /// Returns null on success, otherwise a message.
        /// </summary>
        public static string Forward(string incidentId, Route target, string reason, User by)
        {
            Incident incident = Get(incidentId);
            if (incident == null) return "This case no longer exists.";
            if (target == null || (target.Unit == null && target.Position == null)) return "Choose where to send it.";
            // The university units and the SRC handle different things, so cases never cross between them.
            if (Routing.IsSrcCase(incident) && target.Unit != null)
            {
                return "This is a student issue for the SRC. It can only be passed to another SRC position.";
            }
            if (!Routing.IsSrcCase(incident) && target.Position != null)
            {
                return "This is a safety incident for the university units. It can only be passed to another unit.";
            }
            if (target.Unit == incident.HandlerUnit && target.Position == incident.HandlerPosition)
            {
                return "It is already with " + target.Name + ".";
            }

            // Nobody handles their own report: an SRC member's report can't be sent to their own position.
            User reporter = UserService.GetById(incident.ReporterUserId);
            if (reporter != null && reporter.Role == Roles.Src && target.Position != null && target.Position == reporter.Position)
            {
                return "This was reported by the " + reporter.Position + ", so it can't go to that position.";
            }

            DateTime now = DateTime.Now;
            string from = Routing.HandlerName(incident);
            User newAssignee = null; // the President / coordinator assigns it again
            Db.Incidents.UpdateOne(i => i.IncidentId == incidentId, Builders<Incident>.Update
                .Set(i => i.HandlerUnit, target.Unit)
                .Set(i => i.HandlerPosition, target.Position)
                .Set(i => i.AssignedTo, newAssignee == null ? null : newAssignee.UserId)
                .Set(i => i.AssignedToName, newAssignee == null ? null : newAssignee.FullName)
                .Set(i => i.PassedUp, false)
                .Set(i => i.LastUpdatedAt, (DateTime?)now));

            string notes = "Passed on from " + from + " to " + target.Name + (string.IsNullOrWhiteSpace(reason) ? "." : ": " + reason.Trim());
            Db.IncidentReviews.InsertOne(new IncidentReview
            {
                ManagementId = Db.NextId("MGT"),
                IncidentId = incidentId,
                ReviewerUserId = by.UserId,
                Status = incident.Status,
                Notes = notes,
                ReviewedAt = now
            });
            AuditService.Log(AuditActions.Forwarded, incidentId, from + " to " + target.Name);

            incident.HandlerUnit = target.Unit;
            incident.HandlerPosition = target.Position;
            incident.AssignedTo = newAssignee == null ? null : newAssignee.UserId;
            NotifyHandlers(incident, incidentId + " (" + incident.IncidentType + ") was passed on to you by " + by.FullName, by.UserId);
            NotificationService.ToUser(incident.ReporterUserId,
                "Your report " + incidentId + " is now being handled by " + target.Name, PageKeys.MyReports, incidentId, by.UserId);
            return null;
        }

        /// <summary>
        /// Cases with no update for Incident.OverdueHours are passed up (once per case): unit cases to the
        /// coordinator, student issues to the SRC President:
        /// a note goes in the history and the seniors are notified. Safe to call often.
        /// </summary>
        public static void PassUpOverdue()
        {
            DateTime cutoff = DateTime.Now.AddHours(-Incident.OverdueHours);
            List<Incident> candidates = Db.Incidents.Find(i => !i.PassedUp && (i.LastUpdatedAt == null || i.LastUpdatedAt < cutoff) &&
                                                               i.Status != IncidentStatus.Solved && i.Status != IncidentStatus.Closed)
                .ToList();
            foreach (Incident incident in candidates)
            {
                if (!incident.IsOverdue) continue;
                // Only one copy of the app passes each case up, even if several are open.
                UpdateResult result = Db.Incidents.UpdateOne(i => i.IncidentId == incident.IncidentId && !i.PassedUp,
                    Builders<Incident>.Update.Set(i => i.PassedUp, true));
                if (result.ModifiedCount == 0) continue;

                // Unit cases go up to the coordinator; student issues go up to the SRC President.
                bool srcCase = Routing.IsSrcCase(incident);
                Db.IncidentReviews.InsertOne(new IncidentReview
                {
                    ManagementId = Db.NextId("MGT"),
                    IncidentId = incident.IncidentId,
                    ReviewerUserId = "System",
                    Status = incident.Status,
                    Notes = "No update for " + Incident.OverdueHours + " hours: passed up to " +
                            (srcCase ? "the SRC President." : "the Safety & Support coordinator."),
                    ReviewedAt = DateTime.Now
                });
                foreach (User senior in srcCase ? UserService.GetSeniors() : UserService.GetCoordinators())
                {
                    if (senior.UserId == incident.ReporterUserId) continue;
                    NotificationService.ToUser(senior.UserId,
                        "Overdue: " + incident.IncidentId + " (" + incident.IncidentType + ") with " + Routing.HandlerName(incident) +
                        " has had no update for " + incident.WaitingText, PageKeys.Incidents, incident.IncidentId, null);
                }
            }
        }

        /// <summary>Gives older reports (made before routing existed) a handler. Runs once at start-up.</summary>
        public static void RouteOldReports()
        {
            List<Incident> unrouted = Db.Incidents.Find(i => i.HandlerUnit == null && i.HandlerPosition == null).ToList();
            foreach (Incident incident in unrouted)
            {
                Route route = Routing.For(incident.IncidentType, UserService.GetById(incident.ReporterUserId));
                Db.Incidents.UpdateOne(i => i.IncidentId == incident.IncidentId, Builders<Incident>.Update
                    .Set(i => i.HandlerUnit, route.Unit)
                    .Set(i => i.HandlerPosition, route.Position)
                    .Set(i => i.Kind, IssueCategories.Contains(incident.IncidentType) ? ReportKinds.Issue : ReportKinds.Safety));
            }
        }

        /// <summary>
        /// SOS button: creates an urgent incident that goes straight to campus security (status Escalated)
        /// and alerts every Staff and SRC member.
        /// </summary>
        public static Incident RaiseSos(User user, string location, string details)
        {
            DateTime now = DateTime.Now;
            string description = string.IsNullOrWhiteSpace(details)
                ? "SOS sent with the emergency button. No extra details were given."
                : details.Trim();

            Incident incident = new Incident
            {
                IncidentId = Db.NextId("INC"),
                IncidentType = IncidentTypes.Sos,
                Description = description,
                IncidentDate = now.Date,
                Location = location,
                ReportedAt = now,
                IsAnonymous = false,
                ReporterUserId = user.UserId,
                IsSos = true,
                Kind = ReportKinds.Safety,
                HandlerUnit = Units.Protection,
                SentToDepartment = true, // every Protection Services officer sees it at once
                Status = IncidentStatus.Open,
                LastUpdatedAt = now
            };
            Db.Incidents.InsertOne(incident);

            Db.IncidentReviews.InsertOne(new IncidentReview
            {
                ManagementId = Db.NextId("MGT"),
                IncidentId = incident.IncidentId,
                ReviewerUserId = user.UserId,
                Status = IncidentStatus.Open,
                Notes = "SOS sent. Sent straight to Protection Services (campus security).",
                ReviewedAt = now
            });

            // SOS is a safety matter: it goes to campus security (Protection Services), not the SRC.
            List<User> responders = UserService.GetHandlers(Units.Protection, null);
            responders.AddRange(UserService.GetCoordinators());
            foreach (User guard in responders)
            {
                NotificationService.ToUser(guard.UserId,
                    "SOS from " + user.FullName + " (" + user.UserId + ", " + user.PhoneNumber + ")" + Where(location),
                    PageKeys.Incidents, incident.IncidentId, user.UserId, true);
            }
            return incident;
        }

        /// <summary>
        /// The SRC President / coordinator gives a case to a department, and to one person in it (assignee),
        /// or to the whole department (assignee null) when nobody is chosen. The case then shows that department.
        /// </summary>
        public static void Assign(string incidentId, string department, User assignee, string assignedBy)
        {
            Incident incident = Get(incidentId);
            if (incident == null) return;
            bool srcCase = Routing.IsSrcCase(incident);
            DateTime now = DateTime.Now;

            UpdateDefinition<Incident> update = Builders<Incident>.Update
                .Set(i => i.AssignedTo, assignee == null ? null : assignee.UserId)
                .Set(i => i.AssignedToName, assignee == null ? null : assignee.FullName)
                .Set(i => i.SentToDepartment, assignee == null)
                .Set(i => i.PassedUp, false)
                .Set(i => i.LastUpdatedAt, (DateTime?)now);
            update = srcCase ? update.Set(i => i.HandlerPosition, department) : update.Set(i => i.HandlerUnit, department);
            Db.Incidents.UpdateOne(i => i.IncidentId == incidentId, update);

            string notes = assignee == null
                ? "Given to " + (srcCase ? "the SRC " : "") + department + " (the whole department)."
                : "Assigned to " + assignee.FullName + " (" + department + ").";
            Db.IncidentReviews.InsertOne(new IncidentReview
            {
                ManagementId = Db.NextId("MGT"),
                IncidentId = incidentId,
                ReviewerUserId = assignedBy,
                Status = incident.Status,
                Notes = notes,
                ReviewedAt = now
            });

            // Tell the person (or everyone in the department) that it's theirs now.
            List<User> told = new List<User>();
            if (assignee != null)
            {
                told.Add(assignee);
            }
            else
            {
                foreach (User user in UserService.GetAll())
                {
                    if (Routing.InDepartment(user, department, srcCase)) told.Add(user);
                }
            }
            foreach (User user in told)
            {
                if (user.UserId == incident.ReporterUserId) continue;
                NotificationService.ToUser(user.UserId, incidentId + " (" + incident.IncidentType + ") has been given to you",
                    PageKeys.Incidents, incidentId, assignedBy);
            }
            NotificationService.ToUser(incident.ReporterUserId, "Your report " + incidentId + " is now being handled by " +
                (srcCase ? "the SRC " : "") + department, PageKeys.MyReports, incidentId, assignedBy);
            AuditService.Log(AuditActions.Assigned, incidentId, notes);
        }

        /// <summary>All reviews (status updates) ever made; used for statistics.</summary>
        public static List<IncidentReview> GetAllReviews()
        {
            return Db.IncidentReviews.Find(Builders<IncidentReview>.Filter.Empty).ToList();
        }

        /// <summary>Incidents from the SOS button that are not yet solved or closed, newest first.</summary>
        public static List<Incident> GetActiveSos()
        {
            return Db.Incidents.Find(i => i.IsSos && i.Status != IncidentStatus.Solved && i.Status != IncidentStatus.Closed)
                .SortByDescending(i => i.ReportedAt)
                .ToList();
        }

        /// <summary>
        /// Lets someone follow up an anonymous report: returns it only if the reference AND the secret
        /// tracking code match, otherwise null.
        /// </summary>
        public static Incident FindForTracking(string reference, string trackingCode)
        {
            string id = (reference ?? "").Trim().ToUpperInvariant();
            string code = NormaliseCode(trackingCode);
            if (id.Length == 0 || code.Length == 0) return null;

            Incident incident = Get(id);
            if (incident == null || !incident.IsAnonymous || incident.TrackingCode == null) return null;
            return NormaliseCode(incident.TrackingCode) == code ? incident : null;
        }

        private static string NormaliseCode(string code)
        {
            if (code == null) return "";
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            foreach (char c in code.ToUpperInvariant())
            {
                if (char.IsLetterOrDigit(c)) sb.Append(c);
            }
            return sb.ToString();
        }

        /// <summary>A random code like "K7P-4QX" (no 0/O or 1/I, so it's easy to read and type).</summary>
        private static string NewTrackingCode()
        {
            const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            byte[] bytes = new byte[6];
            using (System.Security.Cryptography.RandomNumberGenerator rng = System.Security.Cryptography.RandomNumberGenerator.Create())
            {
                rng.GetBytes(bytes);
            }
            char[] chars = new char[7];
            int j = 0;
            for (int i = 0; i < 6; i++)
            {
                if (i == 3) chars[j++] = '-';
                chars[j++] = alphabet[bytes[i] % alphabet.Length];
            }
            return new string(chars);
        }

        private static string Where(string location)
        {
            return string.IsNullOrEmpty(location) || location == IncidentLocations.NotSure ? "" : " at " + location;
        }

        public static List<Incident> GetAll()
        {
            return Db.Incidents.Find(Builders<Incident>.Filter.Empty)
                .SortByDescending(i => i.ReportedAt)
                .ToList();
        }

        /// <summary>Reports made by this user (anonymous reports are not linked to anyone, so they are not included).</summary>
        public static List<Incident> GetForReporter(string userId)
        {
            return Db.Incidents.Find(i => i.ReporterUserId == userId)
                .SortByDescending(i => i.ReportedAt)
                .ToList();
        }

        public static Incident Get(string incidentId)
        {
            return Db.Incidents.Find(i => i.IncidentId == incidentId).FirstOrDefault();
        }

        /// <summary>Marks an incident as escalated to campus security and records it in the incident's history.</summary>
        public static void Escalate(string incidentId, string escalatedBy)
        {
            DateTime now = DateTime.Now;

            Db.Incidents.UpdateOne(
                i => i.IncidentId == incidentId,
                Builders<Incident>.Update
                    .Set(i => i.IsEscalated, true)
                    .Set(i => i.EscalatedBy, escalatedBy)
                    .Set(i => i.EscalatedAt, (DateTime?)now)
                    .Set(i => i.LastUpdatedAt, (DateTime?)now)
                    .Set(i => i.Status, IncidentStatus.Escalated));
            AuditService.Log(AuditActions.Escalated, incidentId, "Escalated to campus security");

            Db.IncidentReviews.InsertOne(new IncidentReview
            {
                ManagementId = Db.NextId("MGT"),
                IncidentId = incidentId,
                ReviewerUserId = escalatedBy,
                Status = IncidentStatus.Escalated,
                Notes = "Incident escalated to campus security.",
                ReviewedAt = now
            });

            Incident incident = Get(incidentId);
            if (incident != null)
            {
                // The coordinator gives it to a Protection Services officer.
                foreach (User guard in UserService.GetCoordinators())
                {
                    NotificationService.ToUser(guard.UserId,
                        incidentId + " (" + incident.IncidentType + ") was escalated to campus security",
                        PageKeys.Incidents, incidentId, escalatedBy);
                }
                NotificationService.ToUser(incident.ReporterUserId,
                    "Your report " + incidentId + " was escalated to campus security",
                    PageKeys.MyReports, incidentId, escalatedBy);
            }
        }

        /// <summary>Adds a review / status update (Incident Management Module) and updates the incident's status.</summary>
        public static IncidentReview AddReview(string incidentId, string status, string notes, string reviewerUserId)
        {
            IncidentReview review = new IncidentReview
            {
                ManagementId = Db.NextId("MGT"),
                IncidentId = incidentId,
                ReviewerUserId = reviewerUserId,
                Status = status,
                Notes = notes,
                ReviewedAt = DateTime.Now
            };
            Db.IncidentReviews.InsertOne(review);

            UpdateDefinition<Incident> update = Builders<Incident>.Update
                .Set(i => i.Status, status)
                .Set(i => i.LastUpdatedAt, (DateTime?)review.ReviewedAt);
            if (status == IncidentStatus.Solved || status == IncidentStatus.Closed)
            {
                Incident before = Get(incidentId);
                if (before != null && !before.ResolvedAt.HasValue)
                {
                    update = update.Set(i => i.ResolvedAt, (DateTime?)review.ReviewedAt);
                }
            }
            AuditService.Log(AuditActions.UpdatedStatus, incidentId, "Status set to " + status);
            if (status == IncidentStatus.Escalated)
            {
                update = update
                    .Set(i => i.IsEscalated, true)
                    .Set(i => i.EscalatedBy, reviewerUserId)
                    .Set(i => i.EscalatedAt, (DateTime?)review.ReviewedAt);
            }
            Db.Incidents.UpdateOne(i => i.IncidentId == incidentId, update);

            Incident incident = Get(incidentId);
            if (incident != null)
            {
                string shortNotes = notes.Length > 60 ? notes.Substring(0, 60) + "..." : notes;
                NotificationService.ToUser(incident.ReporterUserId,
                    "Your report " + incidentId + " is now " + status + ": " + shortNotes,
                    PageKeys.MyReports, incidentId, reviewerUserId);
            }
            return review;
        }

        /// <summary>The latest updates across all incidents, newest first (for the staff dashboard).</summary>
        public static List<IncidentReview> GetRecentReviews(int count)
        {
            return Db.IncidentReviews.Find(Builders<IncidentReview>.Filter.Empty)
                .SortByDescending(r => r.ReviewedAt)
                .Limit(count)
                .ToList();
        }

        /// <summary>Number of different incidents marked Solved or Closed since the given time.</summary>
        public static int CountResolvedSince(DateTime since)
        {
            List<IncidentReview> reviews = Db.IncidentReviews
                .Find(r => r.ReviewedAt >= since && (r.Status == IncidentStatus.Solved || r.Status == IncidentStatus.Closed))
                .ToList();
            HashSet<string> ids = new HashSet<string>();
            foreach (IncidentReview review in reviews)
            {
                ids.Add(review.IncidentId);
            }
            return ids.Count;
        }

        public static List<IncidentReview> GetReviews(string incidentId)
        {
            return Db.IncidentReviews.Find(r => r.IncidentId == incidentId)
                .SortBy(r => r.ReviewedAt)
                .ToList();
        }
    }
}
