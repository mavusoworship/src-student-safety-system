using SRC_Form.Models;

namespace SRC_Form
{
    /// <summary>Holds the user who is currently logged in.</summary>
    public static class Session
    {
        public static User CurrentUser { get; private set; }

        public static bool IsLoggedIn
        {
            get { return CurrentUser != null; }
        }

        public static string Role
        {
            get { return CurrentUser == null ? null : CurrentUser.Role; }
        }

        public static void Start(User user)
        {
            CurrentUser = user;
        }

        public static void End()
        {
            CurrentUser = null;
        }
    }
}
