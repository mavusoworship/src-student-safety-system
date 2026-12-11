using System.Linq;
using System.Text.RegularExpressions;

namespace SRC_Form.Helpers
{
    /// <summary>Input checks shared by the forms. Each method returns null when the value is valid, otherwise an error message.</summary>
    public static class Validation
    {
        private static readonly Regex UserIdPattern = new Regex(@"^[A-Za-z0-9]{3,20}$");
        private static readonly Regex NamePattern = new Regex(@"^[A-Za-z][A-Za-z '\-]{0,49}$");
        private static readonly Regex EmailPattern = new Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$");
        // South African numbers: 0XX XXX XXXX or +27 XX XXX XXXX (spaces/dashes allowed).
        private static readonly Regex PhonePattern = new Regex(@"^(0\d{9}|\+27\d{9})$");

        public static string UserId(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "User ID is required.";
            if (!UserIdPattern.IsMatch(value.Trim())) return "User ID must be 3-20 letters or digits (e.g. your student number).";
            return null;
        }

        public static string Name(string value, string fieldName)
        {
            if (string.IsNullOrWhiteSpace(value)) return fieldName + " is required.";
            if (!NamePattern.IsMatch(value.Trim())) return fieldName + " may only contain letters, spaces, hyphens and apostrophes.";
            return null;
        }

        public static string Email(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "Email is required.";
            if (!EmailPattern.IsMatch(value.Trim())) return "Please enter a valid email address.";
            return null;
        }

        public static string Phone(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "Phone number is required.";
            if (!PhonePattern.IsMatch(NormalisePhone(value))) return "Please enter a valid South African phone number, e.g. 0821234567.";
            return null;
        }

        public static string NormalisePhone(string value)
        {
            if (value == null) return string.Empty;
            return new string(value.Where(c => char.IsDigit(c) || c == '+').ToArray());
        }

        public static string Password(string value)
        {
            if (string.IsNullOrEmpty(value)) return "Password is required.";
            if (value.Length < 8) return "Password must be at least 8 characters long.";
            if (!value.Any(char.IsLetter) || !value.Any(char.IsDigit)) return "Password must contain at least one letter and one number.";
            return null;
        }
    }
}
