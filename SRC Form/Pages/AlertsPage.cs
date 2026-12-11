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
    /// Alerts and notices as a feed, newest first, with a category filter.
    /// SRC members also get a "Post a new alert" panel and can delete alerts.
    /// </summary>
    public class AlertsPage : Page
    {
        private const string AllCategories = "All categories";

        private readonly bool _canPost;
        private readonly VStack _feed;
        private readonly Dropdown _filter = new Dropdown();
        private readonly Label _count;
        private List<Alert> _alerts = new List<Alert>();

        public AlertsPage()
        {
            _canPost = Roles.CanPostAlerts(Session.Role);
            Title = "Alerts & Notices";
            Subtitle = _canPost
                ? "Keep students informed. Post safety alerts and general notices."
                : "Safety alerts and notices from the SRC.";

            // Feed with filter bar
            Panel feedPanel = new Panel { BackColor = Theme.Background };
            Panel filterBar = new Panel { Dock = DockStyle.Top, Height = Theme.S(58), Padding = Theme.P(0, 0, 0, 16) };
            HStack filters = new HStack { Dock = DockStyle.Fill };
            _filter.Items.Add(AllCategories);
            _filter.Items.AddRange(AlertCategories.All);
            _filter.SelectedIndex = 0;
            _filter.Width = Theme.S(200);
            _filter.SelectedIndexChanged += delegate { FillFeed(); };
            _count = Theme.Label("", Theme.Font(9.5f), Theme.Muted);
            _count.AutoSize = true;
            _count.Margin = Theme.P(14, 6, 0, 0);
            Button refresh = Theme.Button("Refresh", Theme.ButtonKind.Secondary);
            refresh.Height = Theme.S(38);
            refresh.Margin = Theme.P(14, 0, 0, 0);
            refresh.Click += delegate { OnShown(); };
            filters.Controls.Add(_filter);
            filters.Controls.Add(refresh);
            filters.Controls.Add(_count);
            filterBar.Controls.Add(filters);

            if (_canPost)
            {
                Button newAlert = Theme.Button("+  New alert", Theme.ButtonKind.Gold);
                newAlert.Dock = DockStyle.Right;
                newAlert.Width = Theme.S(150);
                newAlert.Click += delegate { NewAlert(); };
                filterBar.Controls.Add(newAlert);
            }

            _feed = new VStack { Dock = DockStyle.Fill, Padding = Theme.P(0, 0, 6, 0) };
            feedPanel.Controls.Add(_feed);
            feedPanel.Controls.Add(filterBar);

            feedPanel.Dock = DockStyle.Fill;
            _feed.MaxChildWidth = Theme.S(900);
            Controls.Add(feedPanel);
        }

        public override void OnShown()
        {
            try
            {
                _alerts = AlertService.GetAll();
            }
            catch (Exception ex)
            {
                Ui.Error(this, "load the alerts", ex);
                _alerts = new List<Alert>();
            }
            FillFeed();
        }

        private void FillFeed()
        {
            string category = _filter.SelectedIndex > 0 ? _filter.SelectedItem.ToString() : null;
            List<Alert> shown = category == null ? _alerts : _alerts.Where(a => a.Category == category).ToList();

            _feed.SuspendLayout();
            while (_feed.Controls.Count > 0)
            {
                Control old = _feed.Controls[0];
                _feed.Controls.RemoveAt(0);
                old.Dispose();
            }

            if (shown.Count == 0)
            {
                Label empty = UiLayout.Empty(_alerts.Count == 0
                    ? "No alerts have been posted yet."
                    : "No alerts in this category.");
                empty.Height = Theme.S(140);
                _feed.Controls.Add(empty);
            }
            foreach (Alert alert in shown)
            {
                _feed.Controls.Add(new AlertCard(alert, _canPost, DeleteAlert, UnpinAlert));
            }
            _feed.ResumeLayout(true);
            _feed.StretchChildren();

            _count.Text = shown.Count + (shown.Count == 1 ? " alert" : " alerts");
        }

        private void NewAlert()
        {
            using (NewAlertDialog dialog = new NewAlertDialog())
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
            }
            Toast.Success(this, "Alert posted");
            _filter.SelectedIndex = 0;
            OnShown();
        }

        private void UnpinAlert(Alert alert)
        {
            try
            {
                AlertService.Unpin(alert.AlertId);
            }
            catch (Exception ex)
            {
                Ui.Error(this, "unpin the alert", ex);
                return;
            }
            Toast.Success(this, "Alert unpinned");
            BeginInvoke((MethodInvoker)delegate { OnShown(); });
        }

        private void DeleteAlert(Alert alert)
        {
            if (!Ui.Confirm(this, "Delete this alert? Students will no longer see it.")) return;
            try
            {
                AlertService.Delete(alert.AlertId);
            }
            catch (Exception ex)
            {
                Ui.Error(this, "delete the alert", ex);
                return;
            }
            Toast.Success(this, "Alert deleted");
            // Rebuild after the click finishes (the clicked link belongs to a card that is removed).
            BeginInvoke((MethodInvoker)delegate { OnShown(); });
        }

        /// <summary>One alert in the feed: category pill, date, the message, and a delete link for SRC members.</summary>
        private class AlertCard : Card
        {
            private readonly Pill _pill;
            private readonly Label _meta;
            private readonly Label _content;
            private readonly LinkLabel _delete;
            private bool _sizing;

            private readonly LinkLabel _unpin;

            public AlertCard(Alert alert, bool canDelete, Action<Alert> onDelete, Action<Alert> onUnpin)
            {
                Padding = Theme.P(20, 16, 20, 16);
                Margin = Theme.P(0, 0, 0, 12);

                Color fore;
                Color back;
                Theme.CategoryColours(alert.Category, out fore, out back);
                AccentColour = fore;
                _pill = new Pill(alert.Category, fore, back);
                if (alert.IsUrgent && alert.Pinned)
                {
                    // Urgent, pinned alerts stand out in red.
                    AccentColour = Theme.Danger;
                    BorderColour = Theme.Danger;
                    BackColor = Color.FromArgb(254, 246, 247);
                    _pill.SetPill("URGENT \u00B7 " + alert.Category, Color.White, Theme.Danger);
                }

                _meta = Theme.Label(DashboardPage.Friendly(alert.DatePosted) + "  \u00B7  posted by " + alert.SrcUserId,
                    Theme.SmallFont, Theme.Muted);
                _content = new Label
                {
                    Text = alert.Content,
                    Font = Theme.Font(10.5f),
                    ForeColor = Theme.Text,
                    BackColor = Color.Transparent,
                    UseMnemonic = false,
                    AutoSize = false
                };

                Controls.Add(_pill);
                Controls.Add(_meta);
                Controls.Add(_content);

                if (canDelete)
                {
                    _delete = new LinkLabel
                    {
                        Text = "Delete",
                        Font = Theme.Font(9f),
                        AutoSize = true,
                        LinkColor = Theme.Danger,
                        ActiveLinkColor = Theme.Danger,
                        LinkBehavior = LinkBehavior.HoverUnderline
                    };
                    _delete.LinkClicked += delegate { onDelete(alert); };
                    Controls.Add(_delete);

                    if (alert.Pinned)
                    {
                        _unpin = new LinkLabel
                        {
                            Text = "Unpin",
                            Font = Theme.Font(9f),
                            AutoSize = true,
                            LinkColor = Theme.Info,
                            ActiveLinkColor = Theme.Navy,
                            LinkBehavior = LinkBehavior.HoverUnderline
                        };
                        _unpin.LinkClicked += delegate { onUnpin(alert); };
                        Controls.Add(_unpin);
                    }
                }
                Width = Theme.S(600);
                Arrange();
            }

            protected override void OnSizeChanged(EventArgs e)
            {
                base.OnSizeChanged(e);
                Arrange();
            }

            private void Arrange()
            {
                if (_sizing || _content == null) return;
                _sizing = true;
                try
                {
                    int left = Padding.Left;
                    int top = Padding.Top;
                    int width = Width - Padding.Horizontal;

                    _pill.Location = new Point(left, top);
                    int metaLeft = _pill.Right + Theme.S(10);
                    int metaRight = Width - Padding.Right;
                    if (_delete != null)
                    {
                        _delete.Location = new Point(metaRight - _delete.PreferredWidth, top + Theme.S(3));
                        metaRight = _delete.Left - Theme.S(10);
                        if (_unpin != null)
                        {
                            _unpin.Location = new Point(metaRight - _unpin.PreferredWidth, top + Theme.S(3));
                            metaRight = _unpin.Left - Theme.S(10);
                        }
                    }
                    _meta.Bounds = new Rectangle(metaLeft, top, Math.Max(0, metaRight - metaLeft), _pill.Height);

                    int contentTop = top + _pill.Height + Theme.S(10);
                    int contentHeight = WrapLabel.MeasureHeight(_content.Text, _content.Font, width);
                    _content.Bounds = new Rectangle(left, contentTop, width, contentHeight);

                    int height = contentTop + contentHeight + Padding.Bottom;
                    if (Height != height) Height = height;
                }
                finally
                {
                    _sizing = false;
                }
            }
        }
    }
}
