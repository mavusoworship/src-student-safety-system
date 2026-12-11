using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using SRC_Form.Helpers;
using SRC_Form.Models;
using SRC_Form.Services;
using SRC_Form.UI;

namespace SRC_Form.Pages
{
    /// <summary>
    /// Home page in the app-style ("Option B") look, different for each role:
    ///   Student - big navy welcome, red SOS button, tiles for report / my reports / track / messages / alerts / contacts.
    ///   Staff   - campus security desk: round "overdue" button, tiles for my cases / overdue / unassigned / ...
    ///   SRC     - control centre: round "new reports" button, tiles for approvals, alerts, statistics, users, audit.
    /// Urgent pinned alerts and active SOS requests appear as red banners under the welcome area.
    /// </summary>
    public class DashboardPage : Page
    {
        private static readonly Color SosRed = Color.FromArgb(229, 72, 77);
        private static readonly Color PurpleSoft = Color.FromArgb(241, 233, 251);
        private static readonly Color Purple = Color.FromArgb(108, 63, 170);

        private readonly VStack _stack;
        private readonly string _role;

        public DashboardPage()
        {
            _role = Session.Role;
            Title = "Dashboard";
            Subtitle = DateTime.Now.ToString("dddd, d MMMM yyyy");
            Padding = Padding.Empty; // the welcome area runs edge to edge
            _stack = new VStack { Dock = DockStyle.Fill, BackColor = Theme.Background };
            Controls.Add(_stack);
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (_stack != null) _stack.StretchChildren();
        }

        public override void OnShown()
        {
            _stack.SuspendLayout();
            while (_stack.Controls.Count > 0)
            {
                Control old = _stack.Controls[0];
                _stack.Controls.RemoveAt(0);
                old.Dispose();
            }

            if (_role == Roles.Src) BuildSrc();
            else if (_role == Roles.Staff) BuildStaff();
            else BuildStudent();

            // Bottom breathing space
            _stack.Controls.Add(new Panel { Height = Theme.S(20), Margin = Padding.Empty, BackColor = Theme.Background });

            _stack.ResumeLayout(true);
            _stack.StretchChildren();
        }

        // =========================================================================================
        // Student
        // =========================================================================================

        private void BuildStudent()
        {
            User user = Session.CurrentUser;
            List<Incident> mine = IncidentService.GetForReporter(user.UserId);
            long unread = SafeCount(delegate { return MessageService.CountUnread(user); });
            int urgent = SafeCount(delegate { return AlertService.GetPinned().Count; });

            WelcomeHeader header = new WelcomeHeader(DateTime.Now.ToString("dddd, d MMMM"), "Hi " + user.FirstName,
                "You're safe here. Report something, follow up, or get help right now.");
            RoundAction sos = new RoundAction("SOS", "Press for help", SosRed, Color.White);
            sos.Click += delegate { SendSos(); };
            header.SetAction(sos);
            AddHeader(header);

            AddNotices(false);

            int inProgress = mine.Count(i => !i.IsFinished);
            TileGrid tiles = Grid();
            tiles.AddTile(Tile(Theme.Icons.Report, "Report an incident", "Takes about a minute",
                Theme.GoldSoft, Theme.Navy, delegate { Navigate(ShellForm.ReportKey); }));
            tiles.AddTile(Tile(Theme.Icons.Document, "My reports",
                mine.Count == 0 ? "Nothing reported yet" : Plural(mine.Count, "report", "reports") + " \u00B7 " + inProgress + " in progress",
                Theme.InfoSoft, Theme.Info, delegate { Navigate(ShellForm.MyReportsKey); }));
            tiles.AddTile(Tile(Theme.Icons.Search, "Track anonymous", "Reference + tracking code",
                Theme.NeutralSoft, Theme.Navy, delegate { TrackAnonymous(); }));
            tiles.AddTile(Tile(Theme.Icons.Mail, "Messages",
                unread > 0 ? unread + " new from the SRC" : "Talk to the SRC",
                Theme.SuccessSoft, Theme.Success, delegate { Navigate(ShellForm.MessagesKey); }, unread > 0));
            tiles.AddTile(Tile(Theme.Icons.Bell, "Alerts",
                urgent > 0 ? Plural(urgent, "urgent alert", "urgent alerts") : "Latest from the SRC",
                Theme.DangerSoft, Theme.Danger, delegate { Navigate(ShellForm.AlertsKey); }, urgent > 0));
            tiles.AddTile(Tile(Theme.Icons.History, "Office hours", "Mon - Fri, 08:00 - 16:30",
                PurpleSoft, Purple, delegate { ShowHours(); }));
            tiles.AddTile(Tile(Theme.Icons.Info, "Contacts", "Phone numbers, emails, emergency",
                PurpleSoft, Purple, delegate { ShowContacts(); }));
            tiles.AddTile(Tile(Theme.Icons.Mail, "Help assistant", "Quick answers to common questions",
                Theme.InfoSoft, Theme.Info, delegate { ShowHelper(); }));
            AddContent(tiles);
        }

        private void SendSos()
        {
            using (SosDialog dialog = new SosDialog())
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                Ui.Info(this,
                    "Your SOS has been sent (" + dialog.Sent.IncidentId + "). Campus security (Protection Services) has been alerted " +
                    "and can see your name and phone number.\n\n" +
                    "If you are in immediate danger, call SAPS on 10111 (112 from a cellphone) now.");
            }
        }

        private void TrackAnonymous()
        {
            using (TrackReportDialog dialog = new TrackReportDialog())
            {
                dialog.ShowDialog(this);
            }
        }

        private void ShowContacts()
        {
            using (ContactsDialog dialog = new ContactsDialog())
            {
                dialog.ShowDialog(this);
            }
        }

        private void ShowHours()
        {
            using (OfficeHoursDialog dialog = new OfficeHoursDialog())
            {
                dialog.ShowDialog(this);
            }
        }

        private void ShowHelper()
        {
            using (HelperWindow helper = new HelperWindow())
            {
                helper.ShowDialog(this);
            }
        }

        // =========================================================================================
        // Staff
        // =========================================================================================

        private void BuildStaff()
        {
            User user = Session.CurrentUser;
            bool coordinator = Routing.IsCoordinator(user);
            List<Incident> cases = IncidentService.GetVisibleTo(user);
            int mine = cases.Count(i => Routing.IsWorkingOn(user, i) && !i.IsFinished);
            int overdue = cases.Count(i => i.IsOverdue);
            int toAssign = cases.Count(i => i.AssignedTo == null && !i.SentToDepartment && !i.IsFinished);
            int open = cases.Count(i => !i.IsFinished);
            long unread = SafeCount(delegate { return MessageService.CountUnread(user); });

            string eyebrow = (coordinator ? "SAFETY & SUPPORT COORDINATOR" : Routing.UnitOf(user).ToUpperInvariant()) +
                             "  \u00B7  " + DateTime.Now.ToString("dddd, d MMMM");
            WelcomeHeader header = new WelcomeHeader(eyebrow, Greeting() + ", " + user.FirstName,
                coordinator
                    ? "Every safety incident comes to you first. " + Plural(toAssign, "case is", "cases are") +
                      " waiting for you to assign to a unit." + (overdue > 0 ? " " + overdue + " overdue." : "")
                    : Plural(mine, "case has", "cases have") + " been given to you by the coordinator.");
            RoundAction round = coordinator
                ? new RoundAction(toAssign.ToString(), "to assign", Theme.Gold, Theme.Navy)
                : new RoundAction(mine.ToString(), mine == 1 ? "case for you" : "cases for you", Theme.Gold, Theme.Navy);
            round.Click += delegate
            {
                Navigate(ShellForm.IncidentsKey, coordinator ? IncidentsPage.ViewUnassignedArgument : IncidentsPage.ViewMineArgument);
            };
            header.SetAction(round);
            AddHeader(header);

            AddNotices(true);

            TileGrid tiles = Grid();
            if (coordinator)
            {
                tiles.AddTile(Tile(Theme.Icons.Report, "To assign", toAssign == 0 ? "All caught up" : toAssign + " waiting for a unit",
                    Theme.GoldSoft, Theme.Navy, delegate { Navigate(ShellForm.IncidentsKey, IncidentsPage.ViewUnassignedArgument); }, toAssign > 0));
                tiles.AddTile(Tile(Theme.Icons.People, "Team workload", "Who has how many cases",
                    Theme.InfoSoft, Theme.Info, delegate { ShowTeam(); }));
                tiles.AddTile(Tile(Theme.Icons.Info, "Overdue", overdue == 0 ? "Nothing overdue" : overdue + " with no update for 24 h+",
                    Theme.WarningSoft, Theme.Warning, delegate { Navigate(ShellForm.IncidentsKey, IncidentsPage.ViewOverdueArgument); }, overdue > 0));
                tiles.AddTile(Tile(Theme.Icons.List, "All cases", Plural(open, "open case", "open cases") + " across the units",
                    Theme.NeutralSoft, Theme.Navy, delegate { Navigate(ShellForm.IncidentsKey); }));
                int waiting = SafeCount(delegate
                {
                    return UserService.GetAll().FindAll(u => Routing.ManagesUser(user, u) &&
                                                             (u.HasPendingRequest || u.PasswordResetRequestedAt.HasValue)).Count;
                });
                tiles.AddTile(Tile(Theme.Icons.Person, "Our staff", waiting == 0 ? "Approvals and passwords" : waiting + " waiting for you",
                    Theme.NeutralSoft, Theme.Navy, delegate { Navigate(ShellForm.UsersKey); }, waiting > 0));
                tiles.AddTile(Tile(Theme.Icons.History, "Audit log", "Who in the units did what",
                    Theme.NeutralSoft, Theme.Navy, delegate { Navigate(ShellForm.AuditKey); }));
            }
            else
            {
                tiles.AddTile(Tile(Theme.Icons.Person, "My cases", mine == 0 ? "Nothing given to you yet" : Plural(mine, "open case", "open cases"),
                    Theme.InfoSoft, Theme.Info, delegate { Navigate(ShellForm.IncidentsKey, IncidentsPage.ViewMineArgument); }));
                tiles.AddTile(Tile(Theme.Icons.Info, "Overdue", overdue == 0 ? "Nothing overdue" : overdue + " with no update for 24 h+",
                    Theme.WarningSoft, Theme.Warning, delegate { Navigate(ShellForm.IncidentsKey, IncidentsPage.ViewOverdueArgument); }, overdue > 0));
            }
            tiles.AddTile(Tile(Theme.Icons.Mail, "Messages", unread > 0 ? unread + " unread from students" : "Talk to students",
                Theme.SuccessSoft, Theme.Success, delegate { Navigate(ShellForm.MessagesKey); }, unread > 0));
            tiles.AddTile(Tile(Theme.Icons.Chart, "Statistics", "Trends, export to Excel or PDF",
                PurpleSoft, Purple, delegate { Navigate(ShellForm.StatisticsKey); }));
            AddContent(tiles);
        }

        // =========================================================================================
        // SRC
        // =========================================================================================

        private void BuildSrc()
        {
            User user = Session.CurrentUser;
            bool president = Routing.SeesEverything(user);
            List<Incident> cases = IncidentService.GetVisibleTo(user);
            int toAssign = cases.Count(i => i.AssignedTo == null && !i.SentToDepartment && !i.IsFinished);
            int overdue = cases.Count(i => i.IsOverdue);
            int open = cases.Count(i => !i.IsFinished);
            int mine = cases.Count(i => Routing.IsWorkingOn(user, i) && !i.IsFinished);
            long unread = SafeCount(delegate { return MessageService.CountUnread(user); });

            string position = string.IsNullOrEmpty(user.Position) ? "SRC" : "SRC " + user.Position;
            WelcomeHeader header = new WelcomeHeader(position.ToUpperInvariant() + "  \u00B7  " + DateTime.Now.ToString("dddd, d MMMM"),
                Greeting() + ", " + user.FirstName,
                president
                    ? "Every student issue comes to you first. " + Plural(toAssign, "issue is", "issues are") +
                      " waiting for you to assign to a portfolio." + (overdue > 0 ? " " + overdue + " overdue." : "")
                    : Plural(mine, "issue has", "issues have") + " been given to you by the President.");
            RoundAction round = president
                ? new RoundAction(toAssign.ToString(), "to assign", Theme.Gold, Theme.Navy)
                : new RoundAction(mine.ToString(), mine == 1 ? "issue for you" : "issues for you", Theme.Gold, Theme.Navy);
            round.Click += delegate
            {
                Navigate(ShellForm.IncidentsKey, president ? IncidentsPage.ViewUnassignedArgument : IncidentsPage.ViewMineArgument);
            };
            header.SetAction(round);
            AddHeader(header);

            AddNotices(true);

            TileGrid tiles = Grid();
            if (president)
            {
                tiles.AddTile(Tile(Theme.Icons.Report, "To assign", toAssign == 0 ? "All caught up" : toAssign + " waiting for a portfolio",
                    Theme.GoldSoft, Theme.Navy, delegate { Navigate(ShellForm.IncidentsKey, IncidentsPage.ViewUnassignedArgument); }, toAssign > 0));
                tiles.AddTile(Tile(Theme.Icons.People, "Team workload", "Who has how many issues",
                    Theme.InfoSoft, Theme.Info, delegate { ShowTeam(); }));
                tiles.AddTile(Tile(Theme.Icons.Info, "Overdue", overdue == 0 ? "Nothing overdue" : overdue + " with no update for 24 h+",
                    Theme.WarningSoft, Theme.Warning, delegate { Navigate(ShellForm.IncidentsKey, IncidentsPage.ViewOverdueArgument); }, overdue > 0));
                tiles.AddTile(Tile(Theme.Icons.List, "All issues", Plural(open, "open issue", "open issues"),
                    Theme.NeutralSoft, Theme.Navy, delegate { Navigate(ShellForm.IncidentsKey); }));
            }
            else
            {
                tiles.AddTile(Tile(Theme.Icons.Person, "My issues", mine == 0 ? "Nothing given to you yet" : Plural(mine, "open issue", "open issues"),
                    Theme.InfoSoft, Theme.Info, delegate { Navigate(ShellForm.IncidentsKey, IncidentsPage.ViewMineArgument); }));
                tiles.AddTile(Tile(Theme.Icons.Info, "Overdue", overdue == 0 ? "Nothing overdue" : overdue + " with no update for 24 h+",
                    Theme.WarningSoft, Theme.Warning, delegate { Navigate(ShellForm.IncidentsKey, IncidentsPage.ViewOverdueArgument); }, overdue > 0));
            }
            tiles.AddTile(Tile(Theme.Icons.Bell, "Post an alert", "Tell every student at once",
                Theme.GoldSoft, Theme.Navy, delegate { PostAlert(); }));
            tiles.AddTile(Tile(Theme.Icons.Mail, "Messages", unread > 0 ? unread + " unread from students" : "Talk to students",
                Theme.SuccessSoft, Theme.Success, delegate { Navigate(ShellForm.MessagesKey); }, unread > 0));
            tiles.AddTile(Tile(Theme.Icons.Chart, "Statistics & export", "Charts, Excel and PDF",
                PurpleSoft, Purple, delegate { Navigate(ShellForm.StatisticsKey); }));
            if (president)
            {
                int waiting = SafeCount(delegate
                {
                    return UserService.GetPendingRequests().FindAll(u => Routing.ManagesUser(user, u)).Count +
                           UserService.GetPasswordResetRequests().FindAll(u => Routing.ManagesUser(user, u)).Count;
                });
                tiles.AddTile(Tile(Theme.Icons.Person, "Manage users", waiting == 0 ? "Positions, approvals, passwords" : waiting + " waiting for you",
                    Theme.NeutralSoft, Theme.Navy, delegate { Navigate(ShellForm.UsersKey); }, waiting > 0));
                tiles.AddTile(Tile(Theme.Icons.History, "Audit log", "Who did what, and when",
                    Theme.NeutralSoft, Theme.Navy, delegate { Navigate(ShellForm.AuditKey); }));
            }
            AddContent(tiles);
        }

        private void ShowTeam()
        {
            using (TeamDialog dialog = new TeamDialog())
            {
                dialog.ShowDialog(this);
            }
        }

        /// <summary>"Student Counselling Unit (SCU)" -> "SCU"; other names stay as they are.</summary>
        private static string ShortUnit(string unit)
        {
            int open = unit.IndexOf('(');
            int close = unit.IndexOf(')');
            return open >= 0 && close > open ? unit.Substring(open + 1, close - open - 1) : unit;
        }

        private void PostAlert()
        {
            using (NewAlertDialog dialog = new NewAlertDialog())
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
            }
            Toast.Success(this, "Alert posted");
            BeginInvoke((MethodInvoker)delegate { OnShown(); });
        }

        // =========================================================================================
        // Banners under the welcome area
        // =========================================================================================

        private void AddNotices(bool responder)
        {
            User user = Session.CurrentUser;

            // SOS requests go to campus security; the SRC handles student issues and doesn't get them.
            if (responder && user.Role == Roles.Staff)
            {
                List<Incident> active = new List<Incident>();
                try
                {
                    active = IncidentService.GetActiveSos();
                }
                catch (Exception)
                {
                    // Not critical for the dashboard.
                }
                foreach (Incident sos in active.Take(3))
                {
                    User person = null;
                    try
                    {
                        person = UserService.GetById(sos.ReporterUserId);
                    }
                    catch (Exception)
                    {
                        // Show the banner without the name.
                    }
                    string who = person != null ? person.FullName + " (" + person.PhoneNumber + ")" : sos.ReporterUserId;
                    string where = string.IsNullOrEmpty(sos.Location) ? "" : " at " + sos.Location;
                    string id = sos.IncidentId;
                    AddBanner(Theme.Icons.Report, "ACTIVE SOS  \u00B7  " + who + where + ", " + Friendly(sos.ReportedAt) +
                                                  " (" + sos.Status + "). Click to open.",
                        Theme.Danger, Theme.DangerSoft, delegate { Navigate(ShellForm.IncidentsKey, id); });
                }
            }

            List<Alert> pinned = new List<Alert>();
            try
            {
                pinned = AlertService.GetPinned();
            }
            catch (Exception)
            {
                // Not critical for the dashboard.
            }
            foreach (Alert alert in pinned.Take(3))
            {
                string text = alert.Content.Replace("\r", " ").Replace("\n", " ");
                AddBanner(Theme.Icons.Bell, "URGENT  \u00B7  " + text, Theme.Danger, Theme.DangerSoft,
                    delegate { Navigate(ShellForm.AlertsKey); });
            }

            if (user.HasPendingRequest)
            {
                AddBanner(Theme.Icons.Info, "Your request for " + Roles.DisplayName(user.RequestedRole) +
                                            " access is waiting for approval by an SRC member. Until then you can use the app as a student.",
                    Theme.Info, Theme.InfoSoft, null);
            }
            else if (user.RequestDecision == RequestDecisions.Declined && user.Role == Roles.Student &&
                     user.DecidedAt.HasValue && user.DecidedAt.Value > DateTime.Now.AddDays(-14))
            {
                AddBanner(Theme.Icons.Info, "Your request for " + Roles.DisplayName(user.DecidedRole) +
                                            " access was declined. If you think this is a mistake, please contact the SRC office.",
                    Theme.Warning, Theme.WarningSoft, null);
            }
        }

        private void AddBanner(string glyph, string text, Color accent, Color back, EventHandler onClick)
        {
            Banner banner = new Banner(glyph, text, accent, back, 52);
            if (onClick != null) MakeClickable(banner, onClick);
            AddContent(banner);
            banner.Margin = new Padding(Theme.S(44), 0, Theme.S(44), Theme.S(16));
        }

        private static void MakeClickable(Control control, EventHandler onClick)
        {
            control.Cursor = Cursors.Hand;
            control.Click += onClick;
            foreach (Control child in control.Controls)
            {
                MakeClickable(child, onClick);
            }
        }

        // =========================================================================================
        // Helpers
        // =========================================================================================

        private void AddHeader(WelcomeHeader header)
        {
            header.Margin = Theme.P(0, 0, 0, 28);
            _stack.Controls.Add(header);
        }

        /// <summary>Adds a block with the page's side margins.</summary>
        private void AddContent(Control control)
        {
            control.Margin = new Padding(Theme.S(44), 0, Theme.S(44), Theme.S(24));
            _stack.Controls.Add(control);
        }

        private static TileGrid Grid()
        {
            return new TileGrid();
        }

        private ActionTile Tile(string glyph, string title, string subtitle, Color iconBack, Color iconColour, EventHandler onClick)
        {
            return Tile(glyph, title, subtitle, iconBack, iconColour, onClick, false);
        }

        private ActionTile Tile(string glyph, string title, string subtitle, Color iconBack, Color iconColour, EventHandler onClick, bool alert)
        {
            ActionTile tile = new ActionTile(glyph, title, subtitle, iconBack, iconColour) { Alert = alert };
            tile.Click += onClick;
            return tile;
        }

        private static int SafeCount(Func<int> count)
        {
            try
            {
                return count();
            }
            catch (Exception)
            {
                return 0;
            }
        }

        private static long SafeCount(Func<long> count)
        {
            try
            {
                return count();
            }
            catch (Exception)
            {
                return 0;
            }
        }

        private static string Greeting()
        {
            int hour = DateTime.Now.Hour;
            if (hour < 12) return "Good morning";
            if (hour < 18) return "Good afternoon";
            return "Good evening";
        }

        private static string Plural(int count, string one, string many)
        {
            return count + " " + (count == 1 ? one : many);
        }

        /// <summary>"today at 14:05", "yesterday at 09:10", "3 days ago" or a date.</summary>
        public static string Friendly(DateTime when)
        {
            int days = (DateTime.Today - when.Date).Days;
            if (days == 0) return "today at " + when.ToString("HH:mm");
            if (days == 1) return "yesterday at " + when.ToString("HH:mm");
            if (days > 1 && days < 7) return days + " days ago";
            return when.ToString("d MMM yyyy");
        }
    }

    /// <summary>Emergency and support numbers (national numbers; campus numbers can be added here by the SRC).</summary>
    public class SafetyContactsDialog : ModalDialog
    {
        public SafetyContactsDialog()
            : base("Safety contacts", "Save these numbers in your phone. For campus security right now, use the SOS button.", "Close", 480)
        {
            Body.Controls.Add(Row("Police (SAPS)", "10111"));
            Body.Controls.Add(Row("Emergency from a cellphone", "112"));
            Body.Controls.Add(Row("GBV Command Centre (24 hours)", "0800 428 428"));
            Body.Controls.Add(Row("SADAG mental health helpline", "0800 567 567"));
            FinishLayout();
        }

        private static Control Row(string name, string number)
        {
            Panel row = new Panel { Height = Theme.LineHeight(Theme.SemiBold(12f)) + Theme.S(18), Margin = Padding.Empty, BackColor = Theme.Surface };
            Label label = Theme.Label(name, Theme.Font(10.5f), Theme.Text);
            label.Dock = DockStyle.Fill;
            Label value = Theme.Label(number, Theme.SemiBold(12f), Theme.Danger);
            value.Dock = DockStyle.Right;
            value.Width = Theme.S(150);
            value.TextAlign = ContentAlignment.MiddleRight;
            row.Controls.Add(label);
            row.Controls.Add(value);
            return row;
        }
    }
}
