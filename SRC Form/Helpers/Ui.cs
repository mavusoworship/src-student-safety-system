using System;
using System.Windows.Forms;

namespace SRC_Form.Helpers
{
    /// <summary>Small helpers for consistent message boxes.</summary>
    public static class Ui
    {
        public const string AppTitle = "SRC Student Safety Management System";

        public static void Info(IWin32Window owner, string message)
        {
            MessageBox.Show(owner, message, AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        public static void Warn(IWin32Window owner, string message)
        {
            MessageBox.Show(owner, message, AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        public static bool Confirm(IWin32Window owner, string message)
        {
            return MessageBox.Show(owner, message, AppTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        }

        /// <summary>Shows a database/unexpected error without crashing the app.</summary>
        public static void Error(IWin32Window owner, string action, Exception ex)
        {
            MessageBox.Show(owner,
                "Could not " + action + ".\n\n" + ex.Message +
                "\n\nCheck that MongoDB is running and that the connection string in App.config is correct.",
                AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
