using System;
using System.Threading;
using System.Windows.Forms;
using SRC_Form.Helpers;
using SRC_Form.Services;
using SRC_Form.UI;

namespace SRC_Form
{
    internal static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// Flow: Log in (or create an account) -> POPIA consent (first time only) -> main window.
        /// Logging out returns to the login window.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Theme.Init(); // DPI awareness + scaling; must run before any window is created
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Show a friendly message instead of crashing if something unexpected goes wrong.
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += OnThreadException;

            // Demo SRC members and unit staff (fake emails), and routing for older reports.
            // If MongoDB isn't running yet, the login window explains; this just skips quietly.
            try
            {
                DemoData.Ensure();
            }
            catch (Exception)
            {
                // Not needed to start the app.
            }

            while (true)
            {
                using (AuthForm auth = new AuthForm())
                {
                    if (auth.ShowDialog() != DialogResult.OK)
                    {
                        return; // the login window was closed
                    }
                }

                bool loggedOut;
                try
                {
                    if (EnsurePasswordChanged() && EnsureConsent())
                    {
                        using (ShellForm shell = new ShellForm())
                        {
                            shell.ShowDialog();
                            loggedOut = shell.LoggedOut;
                        }
                    }
                    else
                    {
                        loggedOut = true; // no consent: back to the login window
                    }
                }
                catch (Exception ex)
                {
                    Ui.Error(null, "continue", ex);
                    loggedOut = true;
                }
                finally
                {
                    Session.End();
                }

                if (!loggedOut)
                {
                    return; // the main window was closed: exit the app
                }
            }
        }

        /// <summary>After an SRC password reset the user must choose their own password before going on.</summary>
        private static bool EnsurePasswordChanged()
        {
            if (!Session.CurrentUser.MustChangePassword) return true;
            using (Pages.ChangePasswordDialog dialog = new Pages.ChangePasswordDialog(true))
            {
                return dialog.ShowDialog() == DialogResult.OK;
            }
        }

        /// <summary>Every user must accept the POPIA consent before using the system.</summary>
        private static bool EnsureConsent()
        {
            if (ConsentService.HasConsented(Session.CurrentUser.UserId))
            {
                return true;
            }

            using (ConsentDialog dialog = new ConsentDialog())
            {
                return dialog.ShowDialog() == DialogResult.OK;
            }
        }

        private static void OnThreadException(object sender, ThreadExceptionEventArgs e)
        {
            Ui.Error(null, "complete that action", e.Exception);
        }
    }
}
