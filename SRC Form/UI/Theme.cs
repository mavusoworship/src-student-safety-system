using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace SRC_Form.UI
{
    /// <summary>
    /// One place for the app's look: colours (University of Fort Hare navy and gold), fonts, spacing
    /// and factory methods for the standard buttons and labels. Change a colour here and the whole app follows.
    /// </summary>
    public static class Theme
    {
        // ---- Colours -------------------------------------------------------------------------
        public static readonly Color Navy = Color.FromArgb(6, 33, 62);
        public static readonly Color NavyHover = Color.FromArgb(17, 51, 89);
        public static readonly Color NavyActive = Color.FromArgb(26, 66, 112);
        public static readonly Color NavyText = Color.FromArgb(190, 203, 222);
        public static readonly Color Gold = Color.FromArgb(237, 179, 46);
        public static readonly Color GoldHover = Color.FromArgb(222, 162, 28);
        public static readonly Color GoldSoft = Color.FromArgb(254, 246, 223);

        public static readonly Color Background = Color.FromArgb(243, 244, 248);
        public static readonly Color Surface = Color.White;
        public static readonly Color SurfaceAlt = Color.FromArgb(248, 250, 252);
        public static readonly Color Border = Color.FromArgb(222, 227, 235);
        public static readonly Color Text = Color.FromArgb(24, 33, 46);
        public static readonly Color Muted = Color.FromArgb(104, 115, 131);

        public static readonly Color Info = Color.FromArgb(37, 99, 201);
        public static readonly Color InfoSoft = Color.FromArgb(229, 238, 252);
        public static readonly Color Success = Color.FromArgb(24, 135, 84);
        public static readonly Color SuccessSoft = Color.FromArgb(222, 244, 232);
        public static readonly Color Warning = Color.FromArgb(196, 126, 0);
        public static readonly Color WarningSoft = Color.FromArgb(253, 241, 214);
        public static readonly Color Danger = Color.FromArgb(198, 40, 52);
        public static readonly Color DangerSoft = Color.FromArgb(252, 228, 230);
        public static readonly Color Neutral = Color.FromArgb(100, 110, 124);
        public static readonly Color NeutralSoft = Color.FromArgb(234, 237, 242);

        // ---- Scaling -------------------------------------------------------------------------
        // The app is DPI-aware so text stays sharp on high-resolution laptop screens.
        // Every pixel size in the UI goes through S() so the layout grows with the screen's scaling.

        public static float Scale { get; private set; }

        static Theme()
        {
            Scale = 1f;
        }

        /// <summary>
        /// Call once at start-up, before any window is created. Reads the screen's scaling (100%, 125%, 150%...).
        /// DPI awareness itself is switched on in app.manifest, so Windows and the app agree on sizes.
        /// </summary>
        public static void Init()
        {
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
            {
                Scale = Math.Max(1f, g.DpiX / 96f);
            }
        }

        /// <summary>Height of one line of text in the given font, in pixels.</summary>
        public static int LineHeight(Font font)
        {
            return TextRenderer.MeasureText("Ag", font, Size.Empty, TextFormatFlags.NoPadding).Height;
        }

        /// <summary>
        /// Gives a window its preferred size, but never bigger than the screen.
        /// On small screens (e.g. a laptop at 150%) the window opens maximised.
        /// </summary>
        public static void FitToScreen(Form form, Size preferred, Size minimum)
        {
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            int maxWidth = area.Width - S(16);
            int maxHeight = area.Height - S(16);
            form.MinimumSize = new Size(Math.Min(minimum.Width, maxWidth), Math.Min(minimum.Height, maxHeight));
            form.Size = new Size(Math.Min(preferred.Width, maxWidth), Math.Min(preferred.Height, maxHeight));
            if (preferred.Width > maxWidth || preferred.Height > maxHeight)
            {
                form.WindowState = FormWindowState.Maximized;
            }
        }

        public static int S(int pixels)
        {
            return (int)Math.Round(pixels * Scale);
        }

        public static Size S(int width, int height)
        {
            return new Size(S(width), S(height));
        }

        public static Padding P(int all)
        {
            return new Padding(S(all));
        }

        public static Padding P(int left, int top, int right, int bottom)
        {
            return new Padding(S(left), S(top), S(right), S(bottom));
        }

        // ---- Fonts ---------------------------------------------------------------------------
        public const string FontName = "Segoe UI";
        public const string IconFontName = "Segoe MDL2 Assets";

        public static Font Font(float size)
        {
            return new Font(FontName, size, FontStyle.Regular, GraphicsUnit.Point);
        }

        public static Font Font(float size, FontStyle style)
        {
            return new Font(FontName, size, style, GraphicsUnit.Point);
        }

        public static Font SemiBold(float size)
        {
            return new Font("Segoe UI Semibold", size, FontStyle.Regular, GraphicsUnit.Point);
        }

        public static Font IconFont(float size)
        {
            return new Font(IconFontName, size, FontStyle.Regular, GraphicsUnit.Point);
        }

        public static readonly Font BodyFont = Font(10f);
        public static readonly Font SmallFont = Font(9f);
        public static readonly Font LabelFont = SemiBold(9.5f);
        public static readonly Font ButtonFont = SemiBold(10f);
        public static readonly Font CardTitleFont = SemiBold(12f);
        public static readonly Font HeadingFont = SemiBold(18f);
        public static readonly Font DisplayFont = SemiBold(24f);

        // Segoe MDL2 Assets icon glyphs used in the app.
        public static class Icons
        {
            public const string Home = "\uE80F";
            public const string Report = "\uE7BA";
            public const string List = "\uE8FD";
            public const string Document = "\uE8A5";
            public const string Bell = "\uEA8F";
            public const string Person = "\uE77B";
            public const string People = "\uE716";
            public const string Chart = "\uE9D2";
            public const string History = "\uE81C";
            public const string Lock = "\uE72E";
            public const string Logout = "\uE7E8";
            public const string Search = "\uE721";
            public const string Refresh = "\uE72C";
            public const string Add = "\uE710";
            public const string Delete = "\uE74D";
            public const string Check = "\uE73E";
            public const string Mail = "\uE715";
            public const string Info = "\uE946";
            public const string Shield = "\uEA18";
        }

        // ---- Images --------------------------------------------------------------------------
        private static Image _logo;
        private static Image _logoWhite;
        private static Icon _appIcon;

        /// <summary>The SRC logo (navy) for light backgrounds.</summary>
        public static Image Logo
        {
            get { return _logo ?? (_logo = LoadImage("logo.png")); }
        }

        /// <summary>The SRC logo in white and gold, for the navy sidebar and panels.</summary>
        public static Image LogoWhite
        {
            get { return _logoWhite ?? (_logoWhite = LoadImage("logo-white.png")); }
        }

        public static Icon AppIcon
        {
            get
            {
                if (_appIcon == null)
                {
                    Stream stream = OpenResource("app.ico");
                    if (stream != null)
                    {
                        using (stream)
                        {
                            _appIcon = new Icon(stream);
                        }
                    }
                }
                return _appIcon;
            }
        }

        private static Image LoadImage(string fileName)
        {
            Stream stream = OpenResource(fileName);
            if (stream == null) return null;
            using (stream)
            {
                // Copy into memory so the stream can be closed (GDI+ needs the data to stay alive).
                using (Image temp = Image.FromStream(stream))
                {
                    return new Bitmap(temp);
                }
            }
        }

        private static Stream OpenResource(string fileName)
        {
            Assembly assembly = typeof(Theme).Assembly;
            string name = assembly.GetManifestResourceNames()
                .FirstOrDefault(n => n.EndsWith("." + fileName, StringComparison.OrdinalIgnoreCase));
            return name == null ? null : assembly.GetManifestResourceStream(name);
        }

        /// <summary>Applies the app icon and standard font to a window.</summary>
        public static void ApplyWindow(Form form)
        {
            form.AutoScaleMode = AutoScaleMode.None;
            form.Font = BodyFont;
            form.BackColor = Background;
            form.ForeColor = Text;
            if (AppIcon != null) form.Icon = AppIcon;
        }

        // ---- Labels --------------------------------------------------------------------------
        public static Label Label(string text, Font font, Color colour)
        {
            return new Label
            {
                Text = text,
                Font = font,
                ForeColor = colour,
                BackColor = Color.Transparent,
                AutoSize = false,
                AutoEllipsis = true,
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false,
                Height = LineHeight(font) + S(6)
            };
        }

        public static Label Heading(string text)
        {
            Label label = Label(text, HeadingFont, Text);
            label.Height = LineHeight(HeadingFont) + S(8);
            return label;
        }

        public static Label CardTitle(string text)
        {
            Label label = Label(text, CardTitleFont, Text);
            label.Height = LineHeight(CardTitleFont) + S(8);
            return label;
        }

        public static Label MutedText(string text)
        {
            Label label = Label(text, BodyFont, Muted);
            return label;
        }

        public static Label FieldLabel(string text)
        {
            Label label = Label(text, LabelFont, Text);
            label.Height = LineHeight(LabelFont) + S(8);
            label.TextAlign = ContentAlignment.TopLeft;
            return label;
        }

        // ---- Buttons -------------------------------------------------------------------------
        public enum ButtonKind
        {
            Primary,
            Secondary,
            Danger,
            Gold,
            Link
        }

        public static Button Button(string text, ButtonKind kind)
        {
            Button button = new RoundButton
            {
                Text = text,
                Font = ButtonFont,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Height = S(42),
                Width = S(Math.Max(110, 24 + text.Length * 9)),
                UseVisualStyleBackColor = false,
                UseMnemonic = false,
                TabStop = true
            };
            button.FlatAppearance.BorderSize = 1;
            StyleButton(button, kind);
            return button;
        }

        /// <summary>Gives a control rounded corners (kept up to date when it is resized).</summary>
        public static void RoundCorners(Control control, int radius)
        {
            EventHandler apply = delegate
            {
                if (control.Width <= 0 || control.Height <= 0) return;
                using (System.Drawing.Drawing2D.GraphicsPath path =
                       Drawing.RoundedRect(new Rectangle(0, 0, control.Width, control.Height), radius))
                {
                    Region old = control.Region;
                    control.Region = new Region(path);
                    if (old != null) old.Dispose();
                }
            };
            control.SizeChanged += apply;
            apply(control, EventArgs.Empty);
        }

        public static void StyleButton(Button button, ButtonKind kind)
        {
            switch (kind)
            {
                case ButtonKind.Primary:
                    SetColours(button, Navy, Color.White, Navy, NavyHover);
                    break;
                case ButtonKind.Gold:
                    SetColours(button, Gold, Navy, Gold, GoldHover);
                    break;
                case ButtonKind.Danger:
                    SetColours(button, Danger, Color.White, Danger, Color.FromArgb(196, 48, 54));
                    break;
                case ButtonKind.Link:
                    SetColours(button, Color.Transparent, Info, Color.Transparent, Color.Transparent);
                    button.FlatAppearance.BorderSize = 0;
                    button.Height = S(30);
                    break;
                default:
                    SetColours(button, Surface, Text, Border, SurfaceAlt);
                    break;
            }
        }

        private static void SetColours(Button button, Color back, Color fore, Color border, Color hover)
        {
            button.BackColor = back;
            button.ForeColor = fore;
            // WinForms refuses a transparent border colour, so link-style buttons keep the default border
            // (their border is hidden anyway with BorderSize = 0).
            if (border.A == 255) button.FlatAppearance.BorderColor = border;
            button.FlatAppearance.MouseOverBackColor = hover;
            button.FlatAppearance.MouseDownBackColor = hover;
        }

        // ---- Status colours ------------------------------------------------------------------
        public static void StatusColours(string status, out Color fore, out Color back)
        {
            switch (status)
            {
                case Models.IncidentStatus.Open:
                    fore = Info; back = InfoSoft; break;
                case Models.IncidentStatus.InProgress:
                    fore = Warning; back = WarningSoft; break;
                case Models.IncidentStatus.Escalated:
                    fore = Danger; back = DangerSoft; break;
                case Models.IncidentStatus.Solved:
                    fore = Success; back = SuccessSoft; break;
                default:
                    fore = Neutral; back = NeutralSoft; break;
            }
        }

        public static void CategoryColours(string category, out Color fore, out Color back)
        {
            switch (category)
            {
                case "GBV":
                    fore = Danger; back = DangerSoft; break;
                case "Theft":
                    fore = Warning; back = WarningSoft; break;
                case "Events":
                    fore = Success; back = SuccessSoft; break;
                case "Daily Updates":
                    fore = Info; back = InfoSoft; break;
                default:
                    fore = Navy; back = NeutralSoft; break;
            }
        }
    }
}
