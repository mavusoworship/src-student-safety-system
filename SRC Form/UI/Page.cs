using System.Windows.Forms;

namespace SRC_Form.UI
{
    /// <summary>
    /// Base class for every screen shown inside the main window (dashboard, report form, alerts...).
    /// The main window shows the page's Title and Subtitle in its header.
    /// </summary>
    public class Page : UserControl
    {
        public string Title { get; protected set; }
        public string Subtitle { get; protected set; }

        /// <summary>Lets a page open another page, e.g. the dashboard's "Report an incident" button.</summary>
        public ShellForm Shell { get; internal set; }

        /// <summary>
        /// Optional target passed when the page was opened, e.g. an incident ID to select
        /// or a status to filter by. Null when opened from the menu.
        /// </summary>
        public object Argument { get; internal set; }

        public Page()
        {
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Theme.Background;
            Font = Theme.BodyFont;
            ForeColor = Theme.Text;
            Padding = Theme.P(36, 28, 36, 28);
            DoubleBuffered = true;
        }

        /// <summary>Called each time the page is shown. Load data here.</summary>
        public virtual void OnShown()
        {
        }

        protected void Navigate(string key)
        {
            if (Shell != null) Shell.Navigate(key);
        }

        protected void Navigate(string key, object argument)
        {
            if (Shell != null) Shell.Navigate(key, argument);
        }
    }
}
