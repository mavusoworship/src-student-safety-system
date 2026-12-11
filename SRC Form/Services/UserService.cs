using System;
using System.Collections.Generic;
using MongoDB.Driver;
using SRC_Form.Data;
using SRC_Form.Helpers;
using SRC_Form.Models;

namespace SRC_Form.Services
{
    public static class UserService
    {
        /// <summary>
        /// Creates a new account. Every account starts as a Student. If the person asked for Staff or SRC access,
        /// the request is saved and an SRC member must approve it (pendingApproval = true).
        /// Exception: if there is no SRC member yet, the first SRC request is approved straight away,
        /// so the system always has someone who can approve others.
        /// Returns null on success, otherwise a message to show the user.
        /// </summary>
        public static string Register(User user, string password, string requestedRole, string requestedUnit, out bool pendingApproval)
        {
            if (requestedRole == Roles.Staff && Array.IndexOf(Units.All, requestedUnit) < 0)
            {
                pendingApproval = false;
                return "Please choose the unit you work in.";
            }
            pendingApproval = false;
            user.UserId = user.UserId.Trim();
            user.Email = user.Email.Trim().ToLowerInvariant();

            if (Db.Users.CountDocuments(u => u.UserId == user.UserId) > 0)
            {
                return "An account with the number '" + user.UserId + "' already exists.";
            }
            if (Db.Users.CountDocuments(u => u.Email == user.Email) > 0)
            {
                return "An account with this email address already exists.";
            }

            DateTime now = DateTime.Now;
            user.PasswordHash = PasswordHasher.Hash(password);
            user.CreatedAt = now;
            user.Role = Roles.Student;

            if (requestedRole == Roles.Staff || requestedRole == Roles.Src)
            {
                bool firstSrc = requestedRole == Roles.Src && Db.Users.CountDocuments(u => u.Role == Roles.Src) == 0;
                bool firstStaff = requestedRole == Roles.Staff && GetCoordinators().Count == 0;
                if (firstStaff)
                {
                    // There is no coordinator yet: the first staff member becomes the coordinator, so someone can
                    // assign cases and approve other staff.
                    user.Role = Roles.Staff;
                    user.Unit = requestedUnit;
                    user.IsCoordinator = true;
                    user.RequestDecision = RequestDecisions.Approved;
                    user.DecidedRole = Roles.Staff;
                    user.DecidedBy = "(first coordinator)";
                    user.DecidedAt = now;
                }
                else if (firstSrc)
                {
                    user.Role = Roles.Src;
                    user.Position = SrcPositions.President;
                    user.RequestDecision = RequestDecisions.Approved;
                    user.DecidedRole = Roles.Src;
                    user.DecidedBy = "(first SRC account)";
                    user.DecidedAt = now;
                }
                else
                {
                    user.RequestedRole = requestedRole;
                    user.RequestedUnit = requestedRole == Roles.Staff ? requestedUnit : null;
                    user.RequestedAt = now;
                    pendingApproval = true;
                }
            }

            try
            {
                Db.Users.InsertOne(user);
            }
            catch (MongoWriteException ex)
            {
                // Someone registered the same ID/email at the same moment.
                if (ex.WriteError != null && ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
                {
                    pendingApproval = false;
                    return "An account with this number or email address already exists.";
                }
                throw;
            }

            if (pendingApproval && requestedRole == Roles.Staff)
            {
                // Staff requests go to the coordinator, never to the SRC.
                foreach (User head in GetCoordinators())
                {
                    NotificationService.ToUser(head.UserId,
                        user.FullName + " (" + user.UserId + ") asked to join " + requestedUnit, PageKeys.Users, null, user.UserId);
                }
            }
            else if (pendingApproval)
            {
                NotificationService.ToAudience(Audiences.SrcOnly,
                    user.FullName + " (" + user.UserId + ") asked for SRC access",
                    PageKeys.Users, null, user.UserId, false);
            }
            return null;
        }

        /// <summary>People waiting for Staff/SRC access, oldest request first.</summary>
        public static List<User> GetPendingRequests()
        {
            return Db.Users.Find(u => u.RequestedRole != null)
                .SortBy(u => u.RequestedAt)
                .ToList();
        }

        public static List<User> GetAll()
        {
            return Db.Users.Find(Builders<User>.Filter.Empty)
                .SortBy(u => u.FirstName)
                .ThenBy(u => u.LastName)
                .ToList();
        }

        /// <summary>Gives the user the role they asked for. Returns null on success, otherwise a message.</summary>
        public static string ApproveRequest(string userId, string approvedBy, string position, string unit)
        {
            User user = GetById(userId);
            if (user == null) return "This account no longer exists.";
            if (!user.HasPendingRequest) return "This request has already been handled.";

            if (user.RequestedRole == Roles.Staff) unit = unit ?? user.RequestedUnit;
            string allowed = ManagerProblem(user, user.RequestedRole, unit);
            if (allowed != null) return allowed;
            string assignment = AssignmentProblem(user.RequestedRole, position, unit);
            if (assignment != null) return assignment;

            Db.Users.UpdateOne(u => u.UserId == userId, Builders<User>.Update
                .Set(u => u.RequestedUnit, (string)null)
                .Set(u => u.Role, user.RequestedRole)
                .Set(u => u.Position, user.RequestedRole == Roles.Src ? position : null)
                .Set(u => u.Unit, user.RequestedRole == Roles.Staff ? unit : null)
                .Set(u => u.RequestedRole, (string)null)
                .Set(u => u.RequestDecision, RequestDecisions.Approved)
                .Set(u => u.DecidedRole, user.RequestedRole)
                .Set(u => u.DecidedBy, approvedBy)
                .Set(u => u.DecidedAt, (DateTime?)DateTime.Now));
            NotificationService.ToUser(userId,
                "Your request was approved: you are now " + (user.RequestedRole == Roles.Src ? "SRC " + position : "staff at " + unit) +
                ". Log out and in again to use it.",
                PageKeys.Dashboard, null, approvedBy);
            AuditService.Log(AuditActions.ApprovedAccess, userId, user.RequestedRole == Roles.Src ? "SRC " + position : unit);
            return null;
        }

        /// <summary>Turns down the request; the user stays a Student. Returns null on success, otherwise a message.</summary>
        public static string DeclineRequest(string userId, string declinedBy)
        {
            User user = GetById(userId);
            if (user == null) return "This account no longer exists.";
            if (!user.HasPendingRequest) return "This request has already been handled.";
            if (!Routing.ManagesUser(Session.CurrentUser, user)) return "This request isn't yours to decide.";

            Db.Users.UpdateOne(u => u.UserId == userId, Builders<User>.Update
                .Set(u => u.RequestedRole, (string)null)
                .Set(u => u.RequestedUnit, (string)null)
                .Set(u => u.RequestDecision, RequestDecisions.Declined)
                .Set(u => u.DecidedRole, user.RequestedRole)
                .Set(u => u.DecidedBy, declinedBy)
                .Set(u => u.DecidedAt, (DateTime?)DateTime.Now));
            NotificationService.ToUser(userId,
                "Your request for " + Roles.DisplayName(user.RequestedRole) + " access was declined",
                PageKeys.Dashboard, null, declinedBy);
            AuditService.Log(AuditActions.DeclinedAccess, userId, Roles.DisplayName(user.RequestedRole));
            return null;
        }

        /// <summary>
        /// Changes someone's role directly (e.g. an SRC member's term ends). Any pending request is cleared.
        /// Returns null on success, otherwise a message.
        /// </summary>
        public static string ChangeRole(string userId, string newRole, string changedBy, string position, string unit)
        {
            string assignment = AssignmentProblem(newRole, position, unit);
            if (assignment != null) return assignment;
            if (userId == changedBy) return "You can't change your own role. Ask another SRC member.";
            if (Array.IndexOf(Roles.All, newRole) < 0) return "Unknown role.";

            User user = GetById(userId);
            if (user == null) return "This account no longer exists.";
            string allowed = ManagerProblem(user, newRole, unit);
            if (allowed != null) return allowed;
            if (user.Role == newRole && !user.HasPendingRequest &&
                (newRole != Roles.Src || user.Position == position) && (newRole != Roles.Staff || user.Unit == unit)) return null;

            if (user.Role == Roles.Src && newRole != Roles.Src &&
                Db.Users.CountDocuments(u => u.Role == Roles.Src) <= 1)
            {
                return "There must always be at least one SRC member.";
            }

            if (user.Role == Roles.Src && SrcPositions.IsSenior(user.Position) &&
                (newRole != Roles.Src || !SrcPositions.IsSenior(position)) && GetSeniors().Count <= 1)
            {
                return "There must always be an SRC President or Deputy President to oversee all cases.";
            }

            Db.Users.UpdateOne(u => u.UserId == userId, Builders<User>.Update
                .Set(u => u.Role, newRole)
                .Set(u => u.Position, newRole == Roles.Src ? position : null)
                .Set(u => u.Unit, newRole == Roles.Staff ? unit : null)
                .Set(u => u.IsCoordinator, newRole == Roles.Staff && user.IsCoordinator)
                .Set(u => u.RequestedRole, (string)null)
                .Set(u => u.RequestedUnit, (string)null)
                .Set(u => u.DecidedRole, newRole)
                .Set(u => u.DecidedBy, changedBy)
                .Set(u => u.DecidedAt, (DateTime?)DateTime.Now));
            AuditService.Log(AuditActions.ChangedRole, userId, Routing.TitleOf(user) + " to " +
                (newRole == Roles.Src ? "SRC " + position : newRole == Roles.Staff ? unit : "Student"));
            return null;
        }

        /// <summary>
        /// The SRC and the university units manage their own people: SRC members can only make someone a
        /// Student or SRC member; the coordinator can only make someone a Student or university staff.
        /// Returns null if the logged-in user may do this, otherwise a message.
        /// </summary>
        private static string ManagerProblem(User user, string newRole, string unit)
        {
            User manager = Session.CurrentUser;
            if (manager == null) return null; // start-up tasks
            if (!Routing.ManagesUser(manager, user)) return "This account belongs to " +
                (user.Role == Roles.Staff ? Routing.UnitOf(user) : "the SRC") + ", so you can't change it.";
            if (manager.Role == Roles.Src && newRole == Roles.Staff)
            {
                return "University staff are added by the head of their unit, not by the SRC.";
            }
            if (Routing.IsCoordinator(manager) && newRole == Roles.Src)
            {
                return "SRC members are added by the SRC, not by the university units.";
            }
            return null;
        }

        /// <summary>The Safety &amp; Support coordinator(s), who assign every safety incident.</summary>
        public static List<User> GetCoordinators()
        {
            return Db.Users.Find(u => u.Role == Roles.Staff && u.IsCoordinator).ToList();
        }

        /// <summary>SRC accounts need a position and Staff accounts need a unit.</summary>
        private static string AssignmentProblem(string role, string position, string unit)
        {
            if (role == Roles.Src && Array.IndexOf(SrcPositions.All, position) < 0) return "Choose the SRC position.";
            if (role == Roles.Staff && Array.IndexOf(Units.All, unit) < 0) return "Choose the unit they work in.";
            return null;
        }

        /// <summary>The people who handle cases for a unit or an SRC position.</summary>
        public static List<User> GetHandlers(string unit, string position)
        {
            List<User> handlers = new List<User>();
            if (!string.IsNullOrEmpty(unit))
            {
                foreach (User user in Db.Users.Find(u => u.Role == Roles.Staff).ToList())
                {
                    if (Routing.UnitOf(user) == unit) handlers.Add(user);
                }
            }
            if (!string.IsNullOrEmpty(position))
            {
                foreach (User user in Db.Users.Find(u => u.Role == Roles.Src).ToList())
                {
                    bool match = user.Position == position ||
                                 (position == SrcPositions.President && string.IsNullOrEmpty(user.Position));
                    if (match) handlers.Add(user);
                }
            }
            return handlers;
        }

        /// <summary>SRC President and Deputy President (they oversee every case).</summary>
        public static List<User> GetSeniors()
        {
            return Db.Users.Find(u => u.Role == Roles.Src).ToList().FindAll(u => SrcPositions.IsSenior(u.Position));
        }

        public static long CountPendingRequests()
        {
            return Db.Users.CountDocuments(u => u.RequestedRole != null);
        }

        /// <summary>Returns the user if the ID and password match, otherwise null.</summary>
        public static User Login(string userId, string password)
        {
            if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrEmpty(password)) return null;

            string id = userId.Trim();
            User user = Db.Users.Find(u => u.UserId == id).FirstOrDefault();
            if (user == null) return null;

            return PasswordHasher.Verify(password, user.PasswordHash) ? user : null;
        }

        /// <summary>Changes a user's password. Returns null on success, otherwise a message to show the user.</summary>
        public static string ChangePassword(string userId, string currentPassword, string newPassword)
        {
            User user = GetById(userId);
            if (user == null) return "Your account could not be found.";
            if (!PasswordHasher.Verify(currentPassword, user.PasswordHash)) return "Your current password is incorrect.";

            string problem = Validation.Password(newPassword);
            if (problem != null) return problem;

            Db.Users.UpdateOne(u => u.UserId == userId, Builders<User>.Update
                .Set(u => u.PasswordHash, PasswordHasher.Hash(newPassword))
                .Set(u => u.MustChangePassword, false));
            if (Session.CurrentUser != null && Session.CurrentUser.UserId == userId)
            {
                Session.CurrentUser.MustChangePassword = false;
            }
            return null;
        }

        /// <summary>
        /// Forgot password: the user confirms their number, email and phone. If they match, the request is
        /// saved and SRC members are notified. Returns true if the details matched.
        /// </summary>
        public static bool RequestPasswordReset(string userId, string email, string phone)
        {
            User user = GetById((userId ?? "").Trim());
            if (user == null) return false;
            bool emailMatches = string.Equals(user.Email, (email ?? "").Trim(), StringComparison.OrdinalIgnoreCase);
            bool phoneMatches = user.PhoneNumber == Validation.NormalisePhone(phone);
            if (!emailMatches || !phoneMatches) return false;

            Db.Users.UpdateOne(u => u.UserId == user.UserId,
                Builders<User>.Update.Set(u => u.PasswordResetRequestedAt, (DateTime?)DateTime.Now));
            if (user.Role == Roles.Staff)
            {
                // University staff are looked after by the coordinator.
                foreach (User head in GetCoordinators())
                {
                    NotificationService.ToUser(head.UserId, user.FullName + " (" + user.UserId + ") asked for a password reset",
                        PageKeys.Users, null, user.UserId);
                }
            }
            else
            {
                NotificationService.ToAudience(Audiences.SrcOnly,
                    user.FullName + " (" + user.UserId + ") asked for a password reset", PageKeys.Users, null, user.UserId, false);
            }
            return true;
        }

        public static List<User> GetPasswordResetRequests()
        {
            return Db.Users.Find(u => u.PasswordResetRequestedAt != null).SortBy(u => u.PasswordResetRequestedAt).ToList();
        }

        /// <summary>
        /// SRC: gives the user a new temporary password (returned so it can be passed on in person).
        /// The user must choose their own password the next time they log in.
        /// </summary>
        public static string ResetPassword(string userId)
        {
            string temporary = TemporaryPassword();
            Db.Users.UpdateOne(u => u.UserId == userId, Builders<User>.Update
                .Set(u => u.PasswordHash, PasswordHasher.Hash(temporary))
                .Set(u => u.MustChangePassword, true)
                .Set(u => u.PasswordResetRequestedAt, (DateTime?)null));
            AuditService.Log(AuditActions.ResetPassword, userId, "Temporary password issued");
            return temporary;
        }

        /// <summary>A random temporary password like "Ufh-7KQ2-W9P" (letters and numbers, easy to read).</summary>
        private static string TemporaryPassword()
        {
            const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            byte[] bytes = new byte[7];
            using (System.Security.Cryptography.RandomNumberGenerator rng = System.Security.Cryptography.RandomNumberGenerator.Create())
            {
                rng.GetBytes(bytes);
            }
            System.Text.StringBuilder sb = new System.Text.StringBuilder("Ufh-");
            for (int i = 0; i < bytes.Length; i++)
            {
                if (i == 4) sb.Append('-');
                sb.Append(alphabet[bytes[i] % alphabet.Length]);
            }
            return sb.ToString();
        }

        public static User GetById(string userId)
        {
            if (string.IsNullOrEmpty(userId)) return null;
            return Db.Users.Find(u => u.UserId == userId).FirstOrDefault();
        }
    }
}
