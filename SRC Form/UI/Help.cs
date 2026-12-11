using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using SRC_Form.Models;
using Message = SRC_Form.Models.Message;

namespace SRC_Form.UI
{
    /// <summary>An office's opening hours and contact details.</summary>
    public class CampusOffice
    {
        public string Name;
        public string Handles;
        public string Phone;
        public string Email;
        public string Where;
    }

    /// <summary>
    /// Office hours and contact details for the SRC and every unit.
    /// These are MADE-UP demo details for the project (the 555 numbers and ".example" emails are not real).
    /// Replace them with the real details before using the system for real.
    /// </summary>
    public static class CampusOffices
    {
        public const string Domain = "@ufh-demo.example";

        public static readonly CampusOffice[] All =
        {
            new CampusOffice { Name = "SRC Office", Handles = "Student issues: academics, funding, residence, rules and more",
                Phone = "040 555 0100", Email = "src.office" + Domain, Where = "Student Union Building, Room 12" },
            new CampusOffice { Name = Units.Office, Handles = "Assigns every safety incident to the right unit",
                Phone = "040 555 0200", Email = "safety.coordinator" + Domain, Where = "Admin Building, Ground Floor" },
            new CampusOffice { Name = Units.Protection, Handles = Units.Describe(Units.Protection),
                Phone = "040 555 0111", Email = "protection" + Domain, Where = "Campus Control, Great Hall" },
            new CampusOffice { Name = Units.Gbv, Handles = Units.Describe(Units.Gbv),
                Phone = "040 555 0222", Email = "gbv.office" + Domain, Where = "Student Affairs Building, Room 4" },
            new CampusOffice { Name = Units.Counselling, Handles = Units.Describe(Units.Counselling),
                Phone = "040 555 0233", Email = "scu" + Domain, Where = "Student Affairs Building, Room 9" },
            new CampusOffice { Name = Units.Hiv, Handles = Units.Describe(Units.Hiv),
                Phone = "040 555 0244", Email = "hivaids" + Domain, Where = "Health Care Centre, Wing B" },
            new CampusOffice { Name = Units.Disability, Handles = Units.Describe(Units.Disability),
                Phone = "040 555 0255", Email = "disability" + Domain, Where = "Library Building, Room 2" },
            new CampusOffice { Name = Units.Health, Handles = Units.Describe(Units.Health),
                Phone = "040 555 0266", Email = "healthcare" + Domain, Where = "Health Care Centre, Main Entrance" }
        };

        /// <summary>National emergency numbers (real).</summary>
        public const string Emergency =
            "Police (SAPS): 10111  \u00B7  Emergency from a cellphone: 112  \u00B7  GBV Command Centre (24 h): 0800 428 428  \u00B7  " +
            "SADAG mental health helpline: 0800 567 567";

        public static CampusOffice Find(string name)
        {
            foreach (CampusOffice office in All)
            {
                if (office.Name == name) return office;
            }
            return null;
        }

        /// <summary>"Student Counselling Unit (SCU): 040 555 0233, scu@..."</summary>
        public static string Short(string name)
        {
            CampusOffice office = Find(name);
            return office == null ? name : office.Name + ": " + office.Phone + ", " + office.Email;
        }

        // ---- Office hours (the same for every office) ----------------------------------------------
        public const string WeekdayHours = "Monday to Friday, 08:00 - 16:30";
        public const string LunchHours = "Closed for lunch 13:00 - 14:00";
        public const string Closed = "Closed on weekends and public holidays (and university closure days)";
        public const string AlwaysOpen = "Protection Services (campus security) is open 24 hours a day, every day, including weekends and public holidays";
        public const string AnyTime = "You can send a report in the app at any time. Reports sent after hours are picked up on the next working day; for anything urgent, use SOS";

        /// <summary>The office hours in one short paragraph (for the help assistant).</summary>
        public static string HoursSummary
        {
            get { return "All offices are open " + WeekdayHours + " (" + LunchHours.ToLowerInvariant() + "). " + Closed + ". " + AlwaysOpen + "."; }
        }
    }

    /// <summary>When the offices are open (the same for all of them), and what is always open.</summary>
    public class OfficeHoursDialog : ModalDialog
    {
        public OfficeHoursDialog()
            : base("Office hours", "When you can visit or phone the SRC office and the university units.", "Close", 560)
        {
            Body.Controls.Add(UiLayout.Section("Open"));
            Body.Controls.Add(UiLayout.Meta("Weekdays", CampusOffices.WeekdayHours));
            Body.Controls.Add(UiLayout.Meta("Lunch", CampusOffices.LunchHours));
            Body.Controls.Add(UiLayout.Section("Closed"));
            Body.Controls.Add(new WrapLabel(CampusOffices.Closed + ".", Theme.Font(10f), Theme.Text) { Margin = Theme.P(0, 0, 0, 10) });
            Body.Controls.Add(UiLayout.Section("Always open"));
            Body.Controls.Add(new WrapLabel(CampusOffices.AlwaysOpen + ".", Theme.Font(10f), Theme.Text) { Margin = Theme.P(0, 0, 0, 6) });
            Body.Controls.Add(new WrapLabel(CampusOffices.AnyTime + ".", Theme.Font(10f), Theme.Text) { Margin = Theme.P(0, 0, 0, 10) });
            Body.Controls.Add(new Banner(Theme.Icons.Report, "Emergency numbers (24 hours)  \u00B7  " + CampusOffices.Emergency,
                Theme.Danger, Theme.DangerSoft, 48));
            FinishLayout();
        }
    }

    /// <summary>Contact details of the SRC office and every unit, plus emergency numbers.</summary>
    public class ContactsDialog : ModalDialog
    {
        public ContactsDialog()
            : base("Contacts",
                   "Phone numbers, emails and where to find each office. In an emergency, don't wait: use the SOS button or call the numbers below.",
                   "Close", 620)
        {
            Body.Controls.Add(new Banner(Theme.Icons.Report, "Emergency numbers  \u00B7  " + CampusOffices.Emergency,
                Theme.Danger, Theme.DangerSoft, 48));
            foreach (CampusOffice office in CampusOffices.All)
            {
                Body.Controls.Add(UiLayout.Section(office.Name));
                Body.Controls.Add(new WrapLabel(office.Handles, Theme.Font(9.5f), Theme.Muted) { Margin = Theme.P(0, 0, 0, 6) });
                Body.Controls.Add(UiLayout.Meta("Phone", office.Phone));
                Body.Controls.Add(UiLayout.Meta("Email", office.Email));
                Body.Controls.Add(UiLayout.Meta("Where", office.Where));
            }
            Body.Controls.Add(new WrapLabel("Demo details for the project: the office numbers and emails are made up.",
                Theme.SmallFont, Theme.Muted) { Margin = Theme.P(0, 10, 0, 4) });
            FinishLayout();
        }
    }

    /// <summary>
    /// The built-in help assistant: answers everyday questions from a list of common questions (works offline,
    /// no AI service needed). It copes with small spelling mistakes and different word endings
    /// ("reprot", "reporting"). Urgent words such as "suicide" or "raped" always get the emergency answer first.
    /// </summary>
    public static class HelpAssistant
    {
        private class Answer
        {
            public string Topic;
            public string[] Keywords;
            public string Text;
        }

        public const string Name = "SRC Safety assistant";

        /// <summary>Questions offered as buttons.</summary>
        public static readonly string[] Suggestions =
        {
            "How do I report something?",
            "Can I report anonymously?",
            "How do I track my report?",
            "Who can see my report?",
            "NSFAS or funding problem",
            "Office hours",
            "I forgot my password"
        };

        private static readonly string[] CrisisWords =
        {
            "suicide", "suicidal", "kill myself", "end my life", "want to die", "self harm", "hurt myself", "harm myself"
        };

        private static readonly string[] DangerWords =
        {
            "raped", "rape", "attacked", "being followed", "stabbed", "gun", "knife", "in danger", "help me now"
        };

        private static readonly Answer[] Answers =
        {
            new Answer { Topic = "anonymous", Keywords = new[] { "anonymous", "anonymously", "identity", "my name", "hide", "secret", "nobody knows" }, Text =
                "Yes. On the last step choose \"Anonymously\". Your name and student number are not saved at all.\n" +
                "You'll get a reference number and a tracking code: write both down. With them you can follow the report and " +
                "message the people handling it under \"Track anonymous\", without anyone knowing who you are." },
            new Answer { Topic = "tracking", Keywords = new[] { "track", "tracking", "follow up", "status", "progress", "what happened to", "my report", "my reports" }, Text =
                "Open \"My reports\" to see every report you sent with your name: its status, which department is handling it and every update.\n" +
                "For an anonymous report use \"Track anonymous\" and enter the reference number and tracking code." },
            new Answer { Topic = "privacy", Keywords = new[] { "who can see", "privacy", "popia", "data", "information", "confidential", "see my report" }, Text =
                "Only the people handling it. A student issue is seen by the SRC President and the SRC department it's given to. " +
                "A safety incident is seen by the Safety & Support coordinator and the unit it's given to. " +
                "The SRC never sees safety incidents, and the units never see student issues. Anonymous reports don't include your details at all." },
            new Answer { Topic = "sos", Keywords = new[] { "sos", "unsafe", "scared", "afraid", "urgent", "emergency" }, Text =
                "If you're in danger, press the red SOS button on your dashboard. Campus security (Protection Services) gets your " +
                "name, phone number and location straight away, 24 hours a day.\nYou can also call SAPS on 10111 (112 from a cellphone)." },
            new Answer { Topic = "password", Keywords = new[] { "password", "forgot", "forgotten", "reset", "login", "log in", "cant log", "locked" }, Text =
                "On the login page click \"Forgot password?\" and confirm your number, email and phone. The SRC (or, for staff, " +
                "the Safety & Support coordinator) gives you a temporary password, and you choose your own the next time you log in." },
            new Answer { Topic = "funding", Keywords = new[] { "nsfas", "funding", "bursary", "allowance", "fees", "fee block", "money", "financial", "payment", "refund" }, Text =
                "Report it as a Student issue > \"Funding & NSFAS\". The SRC President gives it to the Student Services department, " +
                "who take it up with the Financial Aid office for you.\n" + CampusOffices.Short("SRC Office") },
            new Answer { Topic = "residence", Keywords = new[] { "residence", "res", "room", "maintenance", "water", "electricity", "warden", "plumbing", "leak", "hostel" }, Text =
                "Report it as a Student issue > \"Residence\". The SRC President gives it to the Residence department.\n" +
                "If something is dangerous (a fire, exposed wires, a break-in), report a Safety incident or press SOS instead." },
            new Answer { Topic = "academics", Keywords = new[] { "marks", "mark", "exam", "exams", "lecturer", "results", "registration", "register", "academic", "module", "test", "assignment", "class" }, Text =
                "Report it as a Student issue > \"Academics\". The SRC President gives it to the Academic Affairs department, " +
                "who can follow it up with your faculty." },
            new Answer { Topic = "counselling", Keywords = new[] { "stress", "stressed", "depressed", "depression", "anxiety", "anxious", "counselling", "counsellor", "sad", "lonely", "mental", "overwhelmed", "bullied", "bullying" }, Text =
                "You don't have to deal with it alone. The Student Counselling Unit (SCU) is free and confidential:\n" +
                CampusOffices.Short(Units.Counselling) + "\n" +
                "You can also report a Safety incident (\"Bullying\" or \"Emotional distress\") and a counsellor will contact you. " +
                "SADAG helpline (24 hours): 0800 567 567." },
            new Answer { Topic = "gbv", Keywords = new[] { "gbv", "abuse", "abused", "abusive", "partner", "boyfriend", "girlfriend", "harass", "harassed", "harassment", "sexual", "touched", "assault", "assaulted" }, Text =
                "What happened is not okay, and help is available. Report a Safety incident > \"GBV / sexual assault\" or " +
                "\"Sexual harassment\" (you can stay anonymous). It goes to the GBV Prevention & Gender Diversity Office.\n" +
                CampusOffices.Short(Units.Gbv) + "\nGBV Command Centre (24 hours): 0800 428 428." },
            new Answer { Topic = "hours", Keywords = new[] { "hours", "open", "opening", "closed", "close", "time", "times", "weekend", "holiday", "holidays", "lunch" }, Text =
                CampusOffices.HoursSummary + "\nSee \"Office hours\" for details." },
            new Answer { Topic = "contacts", Keywords = new[] { "contact", "contacts", "phone", "number", "call", "email", "where", "find", "location", "office" }, Text =
                "See \"Contacts\" for every office's phone number, email and where to find it. For example:\n" +
                CampusOffices.Short("SRC Office") + "\n" + CampusOffices.Short(Units.Protection) },
            new Answer { Topic = "waiting", Keywords = new[] { "how long", "wait", "waiting", "no reply", "nobody", "respond", "response", "overdue", "slow", "ignored" }, Text =
                "Every report is given to a department by the SRC President (student issues) or the Safety & Support coordinator " +
                "(safety incidents). If nobody updates it for 24 hours, it is automatically passed back up to them to follow up." },
            new Answer { Topic = "access", Keywords = new[] { "src member", "staff", "join", "access", "approve", "approval", "position" }, Text =
                "When you create an account you can ask for SRC or staff access. SRC requests are approved by the SRC, who give " +
                "you your position. Staff requests are approved by the Safety & Support coordinator, who places you in a unit." },
            new Answer { Topic = "messages", Keywords = new[] { "message", "messages", "chat", "talk", "reply", "speak" }, Text =
                "Open \"Messages\". You can talk to the people handling your report, or send the SRC office a direct message." },
            new Answer { Topic = "consent", Keywords = new[] { "withdraw", "consent", "delete my", "remove my" }, Text =
                "You can withdraw your POPIA consent at any time under Profile & Privacy. You'll be logged out, and asked again " +
                "the next time you log in." },
            // General "report" questions come last, so more specific answers win a tie
            // (e.g. "Can I report anonymously?" is about staying anonymous).
            new Answer { Topic = "reporting", Keywords = new[] { "report", "incident", "complain", "complaint", "submit", "lay a charge" }, Text =
                "Tap \"Report an incident\" on your dashboard. First choose:\n" +
                "\u2022 Safety incident (GBV, theft, assault, bullying, a medical emergency...). It goes to the university units.\n" +
                "\u2022 Student issue (academics, funding, residence...). It goes to the SRC.\n" +
                "Then say when and where it happened, describe it, and send it with your name or anonymously. It takes about a minute." },
            new Answer { Topic = "hello", Keywords = new[] { "hi", "hello", "hey", "molo", "sawubona", "good morning", "good afternoon" }, Text =
                "Hi! I can answer common questions about SRC Safety: reporting, staying anonymous, tracking a report, " +
                "office hours, contacts and more. What would you like to know?" },
            new Answer { Topic = "thanks", Keywords = new[] { "thanks", "thank", "enkosi", "ngiyabonga" }, Text =
                "You're welcome. Stay safe!" }
        };

        /// <summary>Lower case, letters and digits only, single spaces, with a space at each end.</summary>
        private static string Normalise(string text)
        {
            StringBuilder sb = new StringBuilder(" ");
            bool space = true;
            foreach (char c in (text ?? "").ToLowerInvariant())
            {
                if (char.IsLetterOrDigit(c))
                {
                    sb.Append(c);
                    space = false;
                }
                else if (c != '\'' && !space)
                {
                    sb.Append(' ');
                    space = true;
                }
            }
            if (!space) sb.Append(' ');
            return sb.ToString();
        }

        /// <summary>Number of single-letter changes between two words (stops early once it is over max).</summary>
        private static int Distance(string a, string b, int max)
        {
            if (Math.Abs(a.Length - b.Length) > max) return max + 1;
            int[] previous = new int[b.Length + 1];
            int[] current = new int[b.Length + 1];
            for (int j = 0; j <= b.Length; j++) previous[j] = j;
            for (int i = 1; i <= a.Length; i++)
            {
                current[0] = i;
                int rowBest = current[0];
                for (int j = 1; j <= b.Length; j++)
                {
                    int cost = a[i - 1] == b[j - 1] ? 0 : 1;
                    current[j] = Math.Min(Math.Min(current[j - 1] + 1, previous[j] + 1), previous[j - 1] + cost);
                    // Two letters swapped ("reprot") count as one change.
                    if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1])
                    {
                        current[j] = Math.Min(current[j], previous[j - 1]);
                    }
                    rowBest = Math.Min(rowBest, current[j]);
                }
                if (rowBest > max) return max + 1;
                int[] swap = previous;
                previous = current;
                current = swap;
            }
            return previous[b.Length];
        }

        /// <summary>True if the word matches the keyword: the same, a longer form ("reporting"), or one small typo.</summary>
        private static bool WordMatches(string word, string keyword)
        {
            if (word == keyword) return true;
            if (keyword.Length >= 4 && word.StartsWith(keyword)) return true;
            if (keyword.Length >= 5 && word.Length >= 4 && Distance(word, keyword, 1) <= 1) return true;
            if (keyword.Length >= 8 && Distance(word, keyword, 2) <= 2) return true;
            return false;
        }

        /// <summary>Score for one keyword in the question (0 if it isn't there).</summary>
        private static int Score(string normalised, string[] words, string keyword)
        {
            if (keyword.Contains(" "))
            {
                return normalised.Contains(" " + keyword + " ") ? 3 : 0;
            }
            foreach (string word in words)
            {
                if (WordMatches(word, keyword)) return 2;
            }
            return 0;
        }

        private static bool ContainsPhrase(string normalised, string phrase)
        {
            return normalised.Contains(" " + phrase + " ");
        }

        /// <summary>The best answer to a question.</summary>
        public static string Reply(string question)
        {
            string text = Normalise(question);
            string[] words = text.Trim().Split(' ');
            if (text.Trim().Length == 0) return "Type a question, or tap one of the questions above.";

            foreach (string phrase in CrisisWords)
            {
                if (ContainsPhrase(text, phrase))
                {
                    return "I'm really sorry you're feeling this way. You matter, and you don't have to go through this alone.\n" +
                           "Please talk to someone now: SADAG Suicide Crisis Line 0800 567 567 (24 hours), or call 112.\n" +
                           "The Student Counselling Unit can help too: " + CampusOffices.Short(Units.Counselling) + "\n" +
                           "If you're in danger right now, press SOS.";
                }
            }
            foreach (string phrase in DangerWords)
            {
                if (ContainsPhrase(text, phrase))
                {
                    return "If you are in danger right now, press the red SOS button or call SAPS on 10111 (112 from a cellphone). " +
                           "Protection Services (campus security) is available 24 hours.\n" +
                           "For sexual assault or abuse, the GBV Command Centre is open 24 hours on 0800 428 428. " +
                           "When you're safe, you can report it (anonymously if you prefer).";
                }
            }

            Answer best = null;
            int bestScore = 0;
            foreach (Answer answer in Answers)
            {
                int score = 0;
                foreach (string keyword in answer.Keywords)
                {
                    score += Score(text, words, keyword);
                }
                if (score > bestScore)
                {
                    bestScore = score;
                    best = answer;
                }
            }
            if (best != null) return best.Text;

            return "Sorry, I didn't understand \"" + question.Trim() + "\". Try a few words about what you need, for example:\n" +
                   "\u2022 \"report bullying\"\n\u2022 \"NSFAS allowance late\"\n\u2022 \"office hours\"\n\u2022 \"forgot password\"\n" +
                   "or tap one of the questions above. You can also message the SRC office under Messages.";
        }
    }

    /// <summary>Chat window for the help assistant, with suggested questions.</summary>
    public class HelperWindow : Form
    {
        private readonly VStack _list;
        private readonly InputBox _input = new InputBox();

        public HelperWindow()
        {
            Theme.ApplyWindow(this);
            Text = "Help assistant";
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MinimizeBox = false;
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            ClientSize = new Size(Math.Min(Theme.S(640), area.Width - Theme.S(40)), Math.Min(Theme.S(660), area.Height - Theme.S(80)));
            BackColor = Theme.Surface;

            // Header
            Panel header = new Panel { Dock = DockStyle.Top, BackColor = Theme.Navy, Padding = Theme.P(22, 16, 22, 14) };
            Label title = Theme.Label("Help assistant", Theme.SemiBold(14f), Color.White);
            title.Dock = DockStyle.Top;
            Label subtitle = Theme.Label("Answers to common questions. For anything urgent, use SOS or call 10111.", Theme.Font(9.5f), Theme.Gold);
            subtitle.Dock = DockStyle.Top;
            header.Controls.Add(subtitle);
            header.Controls.Add(title);
            header.Height = header.Padding.Vertical + title.Height + subtitle.Height;

            // Suggested questions
            WrapRow suggestions = new WrapRow { Dock = DockStyle.Top, BackColor = Theme.Surface, Padding = Theme.P(16, 12, 16, 4) };
            foreach (string question in HelpAssistant.Suggestions)
            {
                Button chip = Theme.Button(question, Theme.ButtonKind.Secondary);
                chip.Height = Theme.S(34);
                chip.Font = Theme.Font(9f);
                chip.Width = TextRenderer.MeasureText(question, chip.Font).Width + Theme.S(28);
                chip.Margin = Theme.P(0, 0, 8, 8);
                string asked = question;
                chip.Click += delegate { Ask(asked); };
                suggestions.Controls.Add(chip);
            }

            // Conversation
            _list = new VStack { Dock = DockStyle.Fill, BackColor = Theme.SurfaceAlt, Padding = Theme.P(18, 14, 18, 14) };

            // Composer
            Panel composer = new Panel { Dock = DockStyle.Bottom, BackColor = Theme.Surface, Padding = Theme.P(16, 12, 16, 12) };
            Button send = Theme.Button("Ask", Theme.ButtonKind.Primary);
            send.Dock = DockStyle.Right;
            send.Width = Theme.S(100);
            send.Click += delegate { AskTyped(); };
            Panel gap = new Panel { Dock = DockStyle.Right, Width = Theme.S(10), BackColor = Theme.Surface };
            _input.Dock = DockStyle.Fill;
            _input.SetHint("Type your question, e.g. \"How do I report bullying?\"");
            _input.Box.KeyDown += delegate (object s, KeyEventArgs e)
            {
                if (e.KeyCode != Keys.Enter) return;
                e.SuppressKeyPress = true;
                AskTyped();
            };
            composer.Controls.Add(_input);
            composer.Controls.Add(gap);
            composer.Controls.Add(send);
            composer.Height = composer.Padding.Vertical + Math.Max(_input.Height, send.Height);

            Controls.Add(_list);
            Controls.Add(suggestions);
            Controls.Add(header);
            Controls.Add(composer);

            Load += delegate
            {
                // Size the suggestion row to fit its buttons.
                suggestions.PerformLayout();
                int bottom = 0;
                foreach (Control chip in suggestions.Controls) bottom = Math.Max(bottom, chip.Bottom + chip.Margin.Bottom);
                suggestions.Height = bottom + suggestions.Padding.Bottom;
                AddBubble("Hi! I'm the " + HelpAssistant.Name + ". Ask me about reporting, staying anonymous, tracking a report, " +
                          "office hours and more, or tap a question above.", false);
                _input.Focus();
            };
            Resize += delegate { _list.StretchChildren(); };
        }

        private void AskTyped()
        {
            string question = _input.Value.Trim();
            if (question.Length == 0) return;
            _input.Value = string.Empty;
            Ask(question);
        }

        private void Ask(string question)
        {
            AddBubble(question, true);
            AddBubble(HelpAssistant.Reply(question), false);
            _input.Focus();
        }

        private void AddBubble(string text, bool mine)
        {
            Message message = new Message
            {
                Text = text,
                SenderName = mine ? "You" : HelpAssistant.Name,
                SentAt = DateTime.Now
            };
            ChatBubble bubble = new ChatBubble(message, mine);
            _list.Controls.Add(bubble);
            _list.StretchChildren();
            _list.ScrollControlIntoView(bubble);
        }
    }
}
