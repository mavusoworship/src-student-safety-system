using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using SRC_Form.Models;
using SRC_Form.Services;
// Windows Forms also has a class called Message: this file always means the chat message.
using Message = SRC_Form.Models.Message;

namespace SRC_Form.UI
{
    /// <summary>
    /// A conversation: title at the top, chat bubbles in the middle (own messages on the right in navy),
    /// and a box to type a reply at the bottom. Used by the Messages page and the anonymous chat window.
    /// </summary>
    public class ChatView : Card
    {
        private readonly Label _title;
        private readonly Label _subtitle;
        private readonly VStack _messages;
        private readonly Panel _composer;
        private readonly InputBox _input = new InputBox(true);
        private readonly Button _send;
        private readonly Label _error;

        private MessageThread _thread;
        private bool _viewerIsStudent;
        private User _sender;
        private int _shownCount = -1;

        /// <summary>Raised after a message has been sent (so lists can refresh).</summary>
        public event EventHandler MessageSent;

        public ChatView()
        {
            Padding = Theme.P(6);

            Panel header = new Panel { Dock = DockStyle.Top, BackColor = Theme.Surface, Padding = Theme.P(22, 14, 22, 12) };
            _title = Theme.CardTitle("");
            _title.Dock = DockStyle.Top;
            _subtitle = Theme.Label("", Theme.Font(9.5f), Theme.Muted);
            _subtitle.Dock = DockStyle.Top;
            header.Controls.Add(_subtitle);
            header.Controls.Add(_title);
            header.Height = header.Padding.Vertical + _title.Height + _subtitle.Height;
            header.Paint += delegate (object s, PaintEventArgs e)
            {
                using (Pen pen = new Pen(Theme.Border))
                {
                    e.Graphics.DrawLine(pen, 0, header.Height - 1, header.Width, header.Height - 1);
                }
            };

            _messages = new VStack { Dock = DockStyle.Fill, BackColor = Theme.SurfaceAlt, Padding = Theme.P(18, 14, 18, 14) };

            _composer = new Panel { Dock = DockStyle.Bottom, BackColor = Theme.Surface, Padding = Theme.P(16, 12, 16, 12) };
            _composer.Paint += delegate (object s, PaintEventArgs e)
            {
                using (Pen pen = new Pen(Theme.Border))
                {
                    e.Graphics.DrawLine(pen, 0, 0, _composer.Width, 0);
                }
            };
            _input.Height = Math.Max(Theme.S(112), Theme.LineHeight(Theme.Font(10.5f)) * 3 + Theme.S(28));
            _input.MinimumSize = new Size(0, _input.Height);
            _input.MaxLength = MessageService.MaxLength;
            _input.Dock = DockStyle.Fill;
            _input.Box.KeyDown += delegate (object s, KeyEventArgs e)
            {
                // Ctrl+Enter sends; Enter alone makes a new line.
                if (e.KeyCode == Keys.Enter && e.Control)
                {
                    e.SuppressKeyPress = true;
                    Send();
                }
            };
            _send = Theme.Button("Send", Theme.ButtonKind.Primary);
            _send.Dock = DockStyle.Right;
            _send.Width = Theme.S(100);
            _send.Click += delegate { Send(); };
            Panel gap = new Panel { Dock = DockStyle.Right, Width = Theme.S(10), BackColor = Theme.Surface };
            _error = Theme.Label("Ctrl+Enter to send", Theme.SmallFont, Theme.Muted);
            _error.Dock = DockStyle.Bottom;
            _composer.Controls.Add(_input);
            _composer.Controls.Add(gap);
            _composer.Controls.Add(_send);
            _composer.Controls.Add(_error);
            _composer.Height = _composer.Padding.Vertical + _input.Height + _error.Height + Theme.S(12);
            _composer.MinimumSize = new Size(0, _composer.Height);

            Controls.Add(_messages);
            Controls.Add(header);
            Controls.Add(_composer);

            ShowEmpty("Choose a conversation.");
        }

        public MessageThread Thread
        {
            get { return _thread; }
        }

        public void ShowEmpty(string text)
        {
            _thread = null;
            _title.Text = "Messages";
            _subtitle.Text = "";
            _composer.Visible = false;
            ClearMessages();
            Label empty = UiLayout.Empty(text);
            empty.Height = Theme.S(140);
            _messages.Controls.Add(empty);
            _messages.StretchChildren();
        }

        /// <param name="sender">Who is writing: the logged-in user, or null for an anonymous reporter.</param>
        public void ShowThread(MessageThread thread, bool viewerIsStudent, User sender)
        {
            _thread = thread;
            _viewerIsStudent = viewerIsStudent;
            _sender = sender;
            _title.Text = thread.Title;
            _subtitle.Text = thread.Subtitle;
            _composer.Visible = true;
            _shownCount = -1;
            _error.Text = "Ctrl+Enter to send";
            _error.ForeColor = Theme.Muted;
            Reload();
        }

        /// <summary>Reloads the conversation (only redraws if there are new messages).</summary>
        public void Reload()
        {
            if (_thread == null) return;
            List<Message> messages;
            try
            {
                messages = MessageService.GetThread(_thread.ThreadId);
                MessageService.MarkRead(_thread.ThreadId, _viewerIsStudent);
            }
            catch (Exception ex)
            {
                _error.Text = "Could not load messages: " + ex.Message;
                _error.ForeColor = Theme.Danger;
                return;
            }
            if (messages.Count == _shownCount) return;
            _shownCount = messages.Count;

            _messages.SuspendLayout();
            ClearMessages();
            if (messages.Count == 0)
            {
                Label empty = UiLayout.Empty(_viewerIsStudent
                    ? "No messages yet. Write to the SRC below."
                    : "No messages yet. Write to the student below.");
                empty.Height = Theme.S(120);
                _messages.Controls.Add(empty);
            }
            foreach (Message message in messages)
            {
                bool mine = message.FromStudent == _viewerIsStudent;
                _messages.Controls.Add(new ChatBubble(message, mine));
            }
            _messages.ResumeLayout(true);
            _messages.StretchChildren();
            ScrollToEnd();
        }

        private void ScrollToEnd()
        {
            if (_messages.Controls.Count == 0) return;
            Control last = _messages.Controls[_messages.Controls.Count - 1];
            if (IsHandleCreated)
            {
                BeginInvoke((MethodInvoker)delegate { _messages.ScrollControlIntoView(last); });
            }
        }

        private void ClearMessages()
        {
            while (_messages.Controls.Count > 0)
            {
                Control old = _messages.Controls[0];
                _messages.Controls.RemoveAt(0);
                old.Dispose();
            }
        }

        private void Send()
        {
            if (_thread == null) return;
            string problem;
            try
            {
                problem = MessageService.Send(_thread, _viewerIsStudent, _sender, _input.Value);
            }
            catch (Exception ex)
            {
                problem = "Could not send: " + ex.Message;
            }

            if (problem != null)
            {
                _error.Text = problem;
                _error.ForeColor = Theme.Danger;
                return;
            }
            _input.Value = string.Empty;
            _error.Text = "Sent";
            _error.ForeColor = Theme.Success;
            Reload();
            _input.Focus();
            EventHandler handler = MessageSent;
            if (handler != null) handler(this, EventArgs.Empty);
        }
    }

    /// <summary>One chat bubble: own messages right-aligned in navy, others left-aligned in white.</summary>
    public class ChatBubble : Control
    {
        private static readonly Font TextFont = Theme.Font(10f);
        private static readonly Font MetaFont = Theme.Font(8.5f);
        private readonly Message _message;
        private readonly bool _mine;
        private bool _sizing;

        public ChatBubble(Message message, bool mine)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            _message = message;
            _mine = mine;
            BackColor = Theme.SurfaceAlt;
            Margin = Theme.P(0, 0, 0, 12);
            Height = Theme.S(60);
            AccessibleName = (mine ? "You" : message.SenderName) + ": " + message.Text;
        }

        private int BubbleMaxWidth
        {
            get { return Math.Max(Theme.S(160), (int)(Width * 0.72)); }
        }

        private Size TextSize()
        {
            Size measured = TextRenderer.MeasureText(_message.Text, TextFont, new Size(BubbleMaxWidth - Theme.S(28), int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl);
            return measured;
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (_sizing || Width <= 0) return;
            _sizing = true;
            try
            {
                int height = Theme.LineHeight(MetaFont) + Theme.S(4) + TextSize().Height + Theme.S(22);
                if (Height != height) Height = height;
            }
            finally
            {
                _sizing = false;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);

            string meta = (_mine ? "You" : _message.SenderName) + "  \u00B7  " + Pages.DashboardPage.Friendly(_message.SentAt);
            int metaHeight = Theme.LineHeight(MetaFont);
            TextFormatFlags side = _mine ? TextFormatFlags.Right : TextFormatFlags.Left;
            TextRenderer.DrawText(g, meta, MetaFont, new Rectangle(Theme.S(4), 0, Width - Theme.S(8), metaHeight),
                Theme.Muted, side | TextFormatFlags.Top | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);

            Size text = TextSize();
            int bubbleWidth = Math.Min(BubbleMaxWidth, text.Width + Theme.S(28));
            int bubbleHeight = text.Height + Theme.S(18);
            int x = _mine ? Width - bubbleWidth - 1 : 0;
            Rectangle bubble = new Rectangle(x, metaHeight + Theme.S(4), bubbleWidth, bubbleHeight);

            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = Drawing.RoundedRect(bubble, Theme.S(10)))
            {
                using (SolidBrush brush = new SolidBrush(_mine ? Theme.Navy : Theme.Surface))
                {
                    g.FillPath(brush, path);
                }
                if (!_mine)
                {
                    using (Pen pen = new Pen(Theme.Border))
                    {
                        g.DrawPath(pen, path);
                    }
                }
            }
            g.SmoothingMode = SmoothingMode.Default;

            Rectangle textRect = new Rectangle(bubble.X + Theme.S(14), bubble.Y + Theme.S(9), bubble.Width - Theme.S(28), text.Height + Theme.S(2));
            TextRenderer.DrawText(g, _message.Text, TextFont, textRect, _mine ? Color.White : Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl);
        }
    }

    /// <summary>Window with a conversation in it (used for anonymous reports from the Track window).</summary>
    public class ChatWindow : Form
    {
        public ChatWindow(MessageThread thread, bool viewerIsStudent, User sender)
        {
            Theme.ApplyWindow(this);
            Text = "Messages - " + thread.IncidentId;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MinimizeBox = false;
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            ClientSize = new Size(Math.Min(Theme.S(620), area.Width - Theme.S(40)), Math.Min(Theme.S(640), area.Height - Theme.S(80)));
            Padding = Theme.P(16);

            ChatView chat = new ChatView { Dock = DockStyle.Fill, Margin = Padding.Empty };
            Controls.Add(chat);
            Load += delegate { chat.ShowThread(thread, viewerIsStudent, sender); };
        }
    }
}
