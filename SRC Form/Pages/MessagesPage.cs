using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using SRC_Form.Helpers;
using SRC_Form.Models;
using SRC_Form.Services;
using SRC_Form.UI;

namespace SRC_Form.Pages
{
    /// <summary>
    /// Messages between students and the SRC/Staff: a list of conversations on the left and the open
    /// conversation on the right. Conversations are about a report, or direct (not about a report).
    /// Refreshes every 15 seconds so replies appear without reopening the page.
    /// </summary>
    public class MessagesPage : Page
    {
        private readonly bool _responder;
        private readonly VStack _list;
        private readonly ChatView _chat = new ChatView();
        private readonly Timer _refresh;
        private List<MessageThread> _threads = new List<MessageThread>();
        private string _openThreadId;

        public MessagesPage()
        {
            _responder = Roles.CanManageIncidents(Session.Role);
            Title = "Messages";
            bool staff = Session.CurrentUser.Role == Roles.Staff;
            Subtitle = staff
                ? "Talk to students about the cases your unit is handling."
                : _responder
                ? "Talk to students about their issues, or send them a direct message."
                : "Talk to the SRC about your reports, or send the SRC office a message.";

            // ---- Conversation list -----------------------------------------------------------
            Card listCard = new Card { Padding = Theme.P(8) };
            Panel listHeader = new Panel { Dock = DockStyle.Top, BackColor = Theme.Surface, Padding = Theme.P(18, 14, 18, 12) };
            Label listTitle = Theme.CardTitle("Conversations");
            listTitle.Dock = DockStyle.Fill;
            Button start = Theme.Button(_responder ? "+  New message" : "Message the SRC", Theme.ButtonKind.Gold);
            start.Dock = DockStyle.Right;
            start.Width = Theme.S(_responder ? 150 : 170);
            start.Click += delegate { StartConversation(); };
            listHeader.Controls.Add(listTitle);
            // Direct messages are with the SRC office; units talk to students through their cases.
            if (!staff) listHeader.Controls.Add(start);
            listHeader.Height = listHeader.Padding.Vertical + Math.Max(listTitle.Height, start.Height);

            _list = new VStack { Dock = DockStyle.Fill, BackColor = Theme.Surface, Padding = Theme.P(6, 0, 6, 6) };
            listCard.Controls.Add(_list);
            listCard.Controls.Add(listHeader);

            _chat.MessageSent += delegate { LoadThreads(); };

            TableLayoutPanel body = UiLayout.Columns(38f, listCard, _chat);
            body.Dock = DockStyle.Fill;
            Controls.Add(body);

            _refresh = new Timer { Interval = 15000 };
            _refresh.Tick += delegate
            {
                LoadThreads();
                _chat.Reload();
            };
        }

        public override void OnShown()
        {
            LoadThreads();

            string target = Argument as string;
            if (target != null)
            {
                Open(target);
            }
            else if (_threads.Count > 0)
            {
                Open(_threads[0].ThreadId);
            }
            else
            {
                _chat.ShowEmpty(_responder
                    ? "No conversations yet. Open a report in Incident Management and click Messages, or start a new message."
                    : "No conversations yet. Click \"Message the SRC\", or open one of your reports and click Messages.");
            }
            _refresh.Start();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _refresh.Stop();
                _refresh.Dispose();
            }
            base.Dispose(disposing);
        }

        private void LoadThreads()
        {
            try
            {
                _threads = MessageService.GetThreadsFor(Session.CurrentUser);
            }
            catch (Exception ex)
            {
                _refresh.Stop();
                Ui.Error(this, "load your messages", ex);
                return;
            }

            _list.SuspendLayout();
            while (_list.Controls.Count > 0)
            {
                Control old = _list.Controls[0];
                _list.Controls.RemoveAt(0);
                old.Dispose();
            }
            if (_threads.Count == 0)
            {
                _list.Controls.Add(UiLayout.Empty("No conversations yet."));
            }
            foreach (MessageThread thread in _threads)
            {
                string pill = thread.Unread > 0 ? thread.Unread + " new" : DashboardPage.Friendly(thread.LastAt);
                Color fore = thread.Unread > 0 ? Color.White : Theme.Muted;
                Color back = thread.Unread > 0 ? Theme.Danger : Theme.SurfaceAlt;
                ListRow row = new ListRow(thread.Title, thread.Subtitle + "  \u00B7  " + thread.LastText, pill, fore, back)
                {
                    Selected = thread.ThreadId == _openThreadId,
                    Tag = thread.ThreadId
                };
                string id = thread.ThreadId;
                row.Click += delegate { Open(id); };
                _list.Controls.Add(row);
            }
            _list.ResumeLayout(true);
            _list.StretchChildren();
        }

        private void Open(string threadId)
        {
            MessageThread thread = _threads.Find(t => t.ThreadId == threadId);
            if (thread == null)
            {
                try
                {
                    thread = MessageService.FindThread(threadId, _responder);
                }
                catch (Exception ex)
                {
                    Ui.Error(this, "open the conversation", ex);
                    return;
                }
            }

            // Students can only open their own conversations.
            if (thread == null || (!_responder && thread.StudentUserId != Session.CurrentUser.UserId))
            {
                _chat.ShowEmpty("This conversation can't be opened.");
                return;
            }

            _openThreadId = thread.ThreadId;
            _chat.ShowThread(thread, !_responder, Session.CurrentUser);
            foreach (Control control in _list.Controls)
            {
                ListRow row = control as ListRow;
                if (row != null) row.Selected = (string)row.Tag == _openThreadId;
            }
            // Opening marks messages as read: refresh the counts after this click.
            BeginInvoke((MethodInvoker)delegate { LoadThreads(); });
        }

        private void StartConversation()
        {
            if (!_responder)
            {
                Open(MessageThread.DirectThreadId(Session.CurrentUser.UserId));
                return;
            }

            using (FindStudentDialog dialog = new FindStudentDialog())
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                Open(MessageThread.DirectThreadId(dialog.Student.UserId));
            }
        }
    }

    /// <summary>Staff/SRC: choose which student to message, by student number.</summary>
    public class FindStudentDialog : ModalDialog
    {
        private readonly InputBox _number = new InputBox();
        public User Student { get; private set; }

        public FindStudentDialog()
            : base("New message", "Enter the student number of the person you want to message.", "Continue", 460)
        {
            _number.SetHint("e.g. 223028890");
            Body.Controls.Add(new Field("Student number", _number));
            FinishLayout();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _number.Focus();
        }

        protected override bool Save()
        {
            string id = _number.Value.Trim();
            if (id.Length == 0)
            {
                ShowError("Please enter a student number.");
                return false;
            }
            User user;
            try
            {
                user = UserService.GetById(id);
            }
            catch (Exception ex)
            {
                Ui.Error(this, "find the student", ex);
                return false;
            }
            if (user == null)
            {
                ShowError("No account found with the number " + id + ".");
                return false;
            }
            if (user.UserId == Session.CurrentUser.UserId)
            {
                ShowError("You can't message yourself.");
                return false;
            }
            Student = user;
            return true;
        }
    }
}
