using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using SRC_Form.Models;
using SRC_Form.Pages;
using SRC_Form.Services;

namespace SRC_Form.UI
{
    /// <summary>
    /// The main window after login: navy sidebar on the left, page title at the top,
    /// and the current page in the middle. Menu items depend on the user's role.
    /// </summary>
    public class ShellForm : Form
    {
        public const string DashboardKey = PageKeys.Dashboard;
        public const string ReportKey = PageKeys.Report;
        public const string MyReportsKey = PageKeys.MyReports;
        public const string IncidentsKey = PageKeys.Incidents;
        public const string AlertsKey = PageKeys.Alerts;
        public const string ProfileKey = PageKeys.Profile;
        public const string UsersKey = PageKeys.Users;
        public const string MessagesKey = PageKeys.Messages;
        public const string StatisticsKey = PageKeys.Statistics;
        public const string AuditKey = PageKeys.Audit;

        private readonly Panel _content;
        private readonly Label _title;
        private readonly Label _subtitle;
        private readonly FlowLayoutPanel _nav;
        private readonly List<NavItem> _navItems = new List<NavItem>();
        private readonly ToolTip _tips = new ToolTip { InitialDelay = 200, ShowAlways = true };
        private Page _currentPage;

        // Notifications and SOS
        private readonly BellButton _bell = new BellButton();
        private readonly Panel _sosBar;
        private readonly Label _sosText;
        private readonly Timer _poll;
        private DateTime _lastUrgentCheck = DateTime.Now;
        private Notification _currentSos;

        /// <summary>True when the user clicked Log out (go back to the login screen) rather than closing the app.</summary>
        public bool LoggedOut { get; private set; }

        public ShellForm()
        {
            Theme.ApplyWindow(this);
            Text = "SRC Student Safety - University of Fort Hare";
            StartPosition = FormStartPosition.CenterScreen;
            Theme.FitToScreen(this, Theme.S(1280, 800), Theme.S(1000, 620));
            KeyPreview = true;

            User user = Session.CurrentUser;

            // ---- Page area -----------------------------------------------------------------
            _content = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background };

            // ---- Header ----------------------------------------------------------------------
            _title = Theme.Label("", Theme.HeadingFont, Theme.Text);
            _title.Dock = DockStyle.Top;
            _subtitle = Theme.Label("", Theme.Font(10f), Theme.Muted);
            _subtitle.Dock = DockStyle.Top;
            Panel header = new Panel
            {
                Dock = DockStyle.Top,
                BackColor = Theme.Surface,
                Padding = Theme.P(36, 16, 36, 14)
            };
            header.Height = header.Padding.Vertical + _title.Height + _subtitle.Height;
            header.Paint += delegate (object s, PaintEventArgs e)
            {
                using (Pen pen = new Pen(Theme.Border))
                {
                    e.Graphics.DrawLine(pen, 0, header.Height - 1, header.Width, header.Height - 1);
                }
            };
            Panel bellHolder = new Panel { Dock = DockStyle.Right, Width = _bell.Width + Theme.S(4), BackColor = Theme.Surface };
            _bell.Location = new Point(0, Math.Max(0, (header.Height - header.Padding.Vertical - _bell.Height) / 2));
            _bell.Click += delegate { ShowNotifications(); };
            bellHolder.Controls.Add(_bell);

            header.Controls.Add(_subtitle);
            header.Controls.Add(_title);
            header.Controls.Add(bellHolder); // added last = docked first, on the right

            // Red bar that appears for Staff/SRC when an SOS comes in, until they open or dismiss it.
            _sosBar = new Panel { Dock = DockStyle.Top, BackColor = Theme.Danger, Visible = false, Padding = Theme.P(36, 10, 36, 10) };
            _sosText = Theme.Label("", Theme.SemiBold(11f), Color.White);
            _sosText.Dock = DockStyle.Fill;
            Button sosOpen = Theme.Button("Open", Theme.ButtonKind.Secondary);
            sosOpen.Dock = DockStyle.Right;
            sosOpen.Width = Theme.S(100);
            sosOpen.Click += delegate
            {
                Notification sos = _currentSos;
                HideSos();
                if (sos != null) Navigate(sos.PageKey, sos.Argument);
            };
            Panel sosGap = new Panel { Dock = DockStyle.Right, Width = Theme.S(10), BackColor = Theme.Danger };
            Button sosDismiss = Theme.Button("Dismiss", Theme.ButtonKind.Primary);
            sosDismiss.Dock = DockStyle.Right;
            sosDismiss.Width = Theme.S(100);
            sosDismiss.BackColor = Theme.Danger;
            sosDismiss.FlatAppearance.BorderColor = Color.White;
            sosDismiss.FlatAppearance.MouseOverBackColor = Color.FromArgb(170, 30, 40);
            sosDismiss.Click += delegate { HideSos(); };
            _sosBar.Controls.Add(_sosText);
            _sosBar.Controls.Add(sosDismiss);
            _sosBar.Controls.Add(sosGap);
            _sosBar.Controls.Add(sosOpen);
            _sosBar.Height = _sosText.Height + Theme.S(24) + _sosBar.Padding.Vertical - Theme.S(4);

            // ---- Icon rail (slim navigation down the left) ------------------------------------
            Panel sidebar = new Panel { Dock = DockStyle.Left, Width = Theme.S(88), BackColor = Theme.Navy };

            Panel brand = new Panel { Dock = DockStyle.Top, Height = Theme.S(92), BackColor = Theme.Navy };
            RailBadge badge = new RailBadge();
            badge.Location = new Point((sidebar.Width - badge.Width) / 2, Theme.S(22));
            brand.Controls.Add(badge);
            _tips.SetToolTip(badge, "SRC Safety - University of Fort Hare");

            _nav = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = Theme.Navy,
                Padding = Padding.Empty,
                AutoScroll = true
            };

            AddNav(DashboardKey, Theme.Icons.Home, "Dashboard");
            bool canManage = Roles.CanManageIncidents(user.Role);
            if (canManage)
            {
                AddNav(IncidentsKey, Theme.Icons.List, "Cases");
                AddNav(StatisticsKey, Theme.Icons.Chart, "Reports & Statistics");
            }
            AddNav(ReportKey, Theme.Icons.Report, "Report an Incident");
            AddNav(MyReportsKey, Theme.Icons.Document, "My Reports");
            AddNav(MessagesKey, Theme.Icons.Mail, "Messages");
            AddNav(AlertsKey, Theme.Icons.Bell, "Alerts & Notices");
            AddSection("ACCOUNT");
            AddNav(ProfileKey, Theme.Icons.Person, "Profile & Privacy");
            if (Routing.CanManageUsers(user))
            {
                AddNav(UsersKey, Theme.Icons.People, user.Role == Roles.Staff ? "Our staff" : "Manage Users");
                AddNav(AuditKey, Theme.Icons.History, "Audit Log");
            }

            // Who is logged in + log out, at the bottom of the rail.
            Panel userPanel = new Panel { Dock = DockStyle.Bottom, BackColor = Theme.Navy };
            Avatar avatar = new Avatar(Initials(user));
            avatar.Location = new Point((sidebar.Width - avatar.Width) / 2, Theme.S(10));
            _tips.SetToolTip(avatar, user.FullName + "\n" + Routing.TitleOf(user) + " \u00B7 " + user.UserId);
            NavItem logout = new NavItem("logout", Theme.Icons.Logout, "Log out")
            {
                Compact = true,
                Location = new Point(0, avatar.Bottom + Theme.S(6)),
                Width = sidebar.Width
            };
            _tips.SetToolTip(logout, "Log out");
            logout.Click += delegate { LogOut(); };
            userPanel.Controls.Add(avatar);
            userPanel.Controls.Add(logout);
            userPanel.Height = logout.Bottom + Theme.S(10);

            sidebar.Controls.Add(_nav);       // fill (docked last)
            sidebar.Controls.Add(brand);      // top
            sidebar.Controls.Add(userPanel);  // bottom

            // Docking order: the control added last is docked first.
            Controls.Add(_content);
            Controls.Add(_sosBar);
            Controls.Add(header);
            Controls.Add(sidebar);

            Load += delegate
            {
                Navigate(DashboardKey);
                RefreshNotifications();
            };

            // Check for new notifications (and SOS alerts) every 30 seconds.
            _poll = new Timer { Interval = 30000 };
            _poll.Tick += delegate { RefreshNotifications(); };
            _poll.Start();
        }

        public static string Initials(User user)
        {
            string first = string.IsNullOrEmpty(user.FirstName) ? "" : user.FirstName.Substring(0, 1);
            string last = string.IsNullOrEmpty(user.LastName) ? "" : user.LastName.Substring(0, 1);
            return (first + last).ToUpperInvariant();
        }

        /// <summary>A thin divider between groups of icons in the rail.</summary>
        private void AddSection(string text)
        {
            Panel divider = new Panel
            {
                Width = Theme.S(88),
                Height = Theme.S(17),
                Margin = Padding.Empty,
                BackColor = Theme.Navy
            };
            divider.Paint += delegate (object s, PaintEventArgs e)
            {
                using (Pen pen = new Pen(Theme.NavyHover))
                {
                    e.Graphics.DrawLine(pen, Theme.S(24), Theme.S(8), divider.Width - Theme.S(24), Theme.S(8));
                }
            };
            _tips.SetToolTip(divider, text);
            _nav.Controls.Add(divider);
        }

        private void AddNav(string key, string glyph, string text)
        {
            NavItem item = new NavItem(key, glyph, text) { Compact = true, Width = Theme.S(88) };
            item.Click += delegate { Navigate(key); };
            _tips.SetToolTip(item, text);
            _navItems.Add(item);
            _nav.Controls.Add(item);
        }

        /// <summary>Shows a page. Pages are created fresh each time so they always show current data.</summary>
        public void Navigate(string key)
        {
            Navigate(key, null);
        }

        /// <param name="argument">Optional target for the page, e.g. an incident ID or a status filter.</param>
        public void Navigate(string key, object argument)
        {
            Page page = CreatePage(key);
            if (page == null) return;
            page.Argument = argument;

            foreach (NavItem item in _navItems)
            {
                item.Selected = item.Key == key;
            }

            _content.SuspendLayout();
            if (_currentPage != null)
            {
                _content.Controls.Remove(_currentPage);
                _currentPage.Dispose();
            }

            page.Shell = this;
            page.Dock = DockStyle.Fill;
            _currentPage = page;
            _content.Controls.Add(page);
            _content.ResumeLayout(true);

            _title.Text = page.Title;
            _subtitle.Text = page.Subtitle;
            ActiveControl = null; // don't leave keyboard focus on the menu

            Cursor = Cursors.WaitCursor;
            try
            {
                page.OnShown();
            }
            catch (Exception ex)
            {
                Helpers.Ui.Error(this, "load this page", ex);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private Page CreatePage(string key)
        {
            switch (key)
            {
                case DashboardKey: return new DashboardPage();
                case ReportKey: return new ReportIncidentPage();
                case MyReportsKey: return new MyReportsPage();
                case IncidentsKey:
                    return Roles.CanManageIncidents(Session.Role) ? new IncidentsPage() : null;
                case AlertsKey: return new AlertsPage();
                case ProfileKey: return new ProfilePage();
                case MessagesKey: return new MessagesPage();
                case StatisticsKey:
                    return Roles.CanManageIncidents(Session.Role) ? new StatisticsPage() : null;
                case AuditKey:
                    return Routing.CanManageUsers(Session.CurrentUser) ? new AuditPage() : null;
                case UsersKey:
                    return Routing.CanManageUsers(Session.CurrentUser) ? new UsersPage() : null;
                default: return null;
            }
        }

        // ---- Notifications ----------------------------------------------------------------------

        private void RefreshNotifications()
        {
            User user = Session.CurrentUser;
            if (user == null) return;
            if (Roles.CanManageIncidents(user.Role))
            {
                try
                {
                    // Cases with no update for 24 hours are passed up to the SRC President.
                    IncidentService.PassUpOverdue();
                }
                catch (Exception)
                {
                    // Tried again at the next check.
                }
            }
            try
            {
                _bell.Count = NotificationService.CountUnread(user);

                long unreadMessages = MessageService.CountUnread(user);
                SetNavText(MessagesKey, unreadMessages > 0 ? "Messages (" + unreadMessages + " unread)" : "Messages");

                if (Roles.CanManageIncidents(user.Role))
                {
                    DateTime checkFrom = _lastUrgentCheck;
                    _lastUrgentCheck = DateTime.Now;
                    List<Notification> urgent = NotificationService.GetUrgentSince(user, checkFrom);
                    if (urgent.Count > 0) ShowSos(urgent[urgent.Count - 1]);
                }
            }
            catch (Exception)
            {
                // The database may be briefly unavailable; try again on the next tick.
            }
        }

        private void SetNavText(string key, string text)
        {
            foreach (NavItem item in _navItems)
            {
                if (item.Key == key && item.Text != text)
                {
                    item.Text = text;
                    item.ShowDot = text.Contains("(");
                    _tips.SetToolTip(item, text);
                    item.Invalidate();
                }
            }
        }

        private void ShowSos(Notification sos)
        {
            _currentSos = sos;
            _sosText.Text = "\u26A0  " + sos.Text + "  \u00B7  " + Pages.DashboardPage.Friendly(sos.CreatedAt);
            _sosBar.Visible = true;
            System.Media.SystemSounds.Exclamation.Play();
            FlashWindow();
        }

        private void HideSos()
        {
            _sosBar.Visible = false;
            _currentSos = null;
        }

        private void FlashWindow()
        {
            // Bring attention to the window if it's in the background.
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate();
        }

        private void ShowNotifications()
        {
            User user = Session.CurrentUser;
            List<Notification> items;
            DateTime seenBefore;
            try
            {
                seenBefore = NotificationService.SeenAt(user);
                items = NotificationService.GetFor(user, 20);
                NotificationService.MarkAllSeen(user);
            }
            catch (Exception ex)
            {
                Helpers.Ui.Error(this, "load your notifications", ex);
                return;
            }
            _bell.Count = 0;

            NotificationsPopup popup = new NotificationsPopup(items, seenBefore, delegate (Notification n)
            {
                if (!string.IsNullOrEmpty(n.PageKey)) Navigate(n.PageKey, n.Argument);
            });
            popup.FormClosed += delegate { popup.Dispose(); };
            popup.ShowUnder(_bell);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _poll.Stop();
            _poll.Dispose();
            base.OnFormClosed(e);
        }

        /// <summary>Called by the Profile page when the user withdraws their POPIA consent.</summary>
        public void ForceLogOut()
        {
            LoggedOut = true;
            Close();
        }

        private void LogOut()
        {
            if (Helpers.Ui.Confirm(this, "Log out of SRC Safety?"))
            {
                LoggedOut = true;
                Close();
            }
        }
    }
}
