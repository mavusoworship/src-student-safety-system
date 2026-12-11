using System;
using System.Drawing;
using System.Windows.Forms;
using SRC_Form.Helpers;
using SRC_Form.Models;
using SRC_Form.Services;
using SRC_Form.UI;

namespace SRC_Form.Pages
{
    /// <summary>
    /// Report an incident in three short steps, so the user only sees a few things at a time:
    ///   1. What happened (type + date)   2. Describe it   3. Review, choose named/anonymous, submit.
    /// Then a confirmation with the reference number.
    /// </summary>
    public class ReportIncidentPage : Page
    {
        private const int MinDescription = 10;
        private const int MaxDescription = 2000;

        private readonly VStack _stack;
        private readonly Card _wizardCard;
        private readonly VStack _wizard;
        private readonly StepIndicator _steps;
        private readonly Card _doneCard;
        private int _step;

        // Step 1
        private readonly ChoiceCard _kindSafety;
        private readonly ChoiceCard _kindIssue;
        private readonly Label _typeQuestion;
        private readonly ChipGroup _type;
        private readonly ChipGroup _issue;
        private readonly WrapLabel _routeHint;
        private Field _whereField;
        private TableLayoutPanel _whenWhere;
        private readonly DateTimePicker _date;
        private readonly Dropdown _location = new Dropdown();
        // Step 2
        private readonly InputBox _description = new InputBox(true);
        private readonly Label _counter;
        // Step 3
        private readonly ChoiceCard _identified;
        private readonly ChoiceCard _anonymous;
        private readonly WrapLabel _summary;

        private readonly Control[] _stepPanels = new Control[3];
        private readonly Label _error;
        private readonly Button _back;
        private readonly Button _next;

        private readonly Label _doneReference;
        private readonly Label _doneCode;
        private readonly WrapLabel _doneText;

        public ReportIncidentPage()
        {
            Title = "Report something";
            Subtitle = "A safety incident or a student issue. Three quick steps; you can stay anonymous.";

            _stack = new VStack { Dock = DockStyle.Fill, MaxChildWidth = Theme.S(760), Padding = Theme.P(0, 0, 0, 40) };

            _stack.Controls.Add(new Banner(Theme.Icons.Info,
                "In an emergency, don't wait: call SAPS on 10111 (112 from a cellphone). GBV Command Centre (24 hours): 0800 428 428.",
                Theme.Danger, Theme.DangerSoft, 48));

            _wizardCard = UiLayout.StackCard(out _wizard);
            _wizardCard.Padding = Theme.P(32, 26, 32, 26);
            _wizard.AutoScroll = false;

            _steps = new StepIndicator("What happened", "Describe it", "Review & send");
            _wizard.Controls.Add(_steps);

            // ---- Step 1: type and date ---------------------------------------------------------
            VStack step1 = StepPanel();
            step1.Controls.Add(Question("What would you like to report?"));
            _kindSafety = new ChoiceCard(ReportKinds.Safety,
                "Something that hurt you or put you at risk: GBV, theft, assault, bullying, a medical emergency...")
            { Margin = Theme.P(0, 0, 0, 10), Checked = true };
            _kindIssue = new ChoiceCard(ReportKinds.Issue,
                "A problem the SRC should take up: academics, funding and NSFAS, residence, gender, rules and appeals...")
            { Margin = Theme.P(0, 0, 0, 18) };
            _kindSafety.CheckedChanged += delegate
            {
                if (!_kindSafety.Checked) return;
                _kindIssue.Checked = false;
                KindChanged();
            };
            _kindIssue.CheckedChanged += delegate
            {
                if (!_kindIssue.Checked) return;
                _kindSafety.Checked = false;
                KindChanged();
            };
            step1.Controls.Add(_kindSafety);
            // Student issues go to the SRC; university staff report safety incidents only.
            if (Session.CurrentUser.Role != Roles.Staff) step1.Controls.Add(_kindIssue);

            _typeQuestion = Question("What kind of incident was it?");
            step1.Controls.Add(_typeQuestion);
            _type = new ChipGroup(IncidentTypes.All, 200);
            _type.SelectionChanged += delegate { UpdateRouteHint(); };
            step1.Controls.Add(_type);
            _issue = new ChipGroup(IssueCategories.All, 200) { Visible = false };
            _issue.SelectionChanged += delegate { UpdateRouteHint(); };
            step1.Controls.Add(_issue);
            _routeHint = new WrapLabel("", Theme.Font(9.5f), Theme.Info) { Margin = Theme.P(0, 0, 0, 14) };
            step1.Controls.Add(_routeHint);
            _date = new DateTimePicker
            {
                Format = DateTimePickerFormat.Long,
                Font = Theme.Font(10.5f),
                MaxDate = DateTime.Today.AddDays(1).AddSeconds(-1), // can't report a future date
                Value = DateTime.Today
            };
            _location.Items.Add("Choose a place...");
            _location.Items.AddRange(IncidentLocations.All);
            _location.SelectedIndex = 0;
            Field dateField = new Field("When did it happen?", _date);
            Field locationField = new Field("Where did it happen?", _location);
            _whereField = locationField;
            TableLayoutPanel whenWhere = UiLayout.Columns(50f, dateField, locationField);
            whenWhere.Height = Math.Max(dateField.Height, locationField.Height);
            whenWhere.Margin = Theme.P(0, 0, 0, 12);
            step1.Controls.Add(whenWhere);
            _whenWhere = whenWhere;
            _stepPanels[0] = step1;

            // ---- Step 2: description -----------------------------------------------------------
            VStack step2 = StepPanel();
            step2.Controls.Add(Question("Describe what happened"));
            step2.Controls.Add(new WrapLabel(
                "Include where it happened, what happened, and who was involved if you know. " +
                "Only the people handling it (and the SRC President, who oversees all cases) can read this.",
                Theme.Font(9.5f), Theme.Muted) { Margin = Theme.P(0, 0, 0, 12) });
            _description.Height = Theme.S(190);
            _description.MaxLength = MaxDescription;
            _description.Margin = Theme.P(0, 0, 0, 4);
            step2.Controls.Add(_description);
            _counter = Theme.Label("0 / " + MaxDescription, Theme.SmallFont, Theme.Muted);
            _counter.TextAlign = ContentAlignment.MiddleRight;
            _counter.Margin = Theme.P(0, 0, 0, 10);
            step2.Controls.Add(_counter);
            _description.Box.TextChanged += delegate { UpdateCounter(); };
            _stepPanels[1] = step2;

            // ---- Step 3: review and send ------------------------------------------------------
            VStack step3 = StepPanel();
            step3.Controls.Add(Question("How would you like to send it?"));
            _identified = new ChoiceCard("With my name",
                "The SRC can contact you for more details, and you can follow the report under My Reports.")
            { Margin = Theme.P(0, 0, 0, 10) };
            _anonymous = new ChoiceCard("Anonymously",
                "Your name and student number are not stored. Keep the reference number to follow up with the SRC office.")
            { Margin = Theme.P(0, 0, 0, 18) };
            _identified.CheckedChanged += delegate { if (_identified.Checked) _anonymous.Checked = false; };
            _anonymous.CheckedChanged += delegate { if (_anonymous.Checked) _identified.Checked = false; };
            step3.Controls.Add(_identified);
            step3.Controls.Add(_anonymous);
            step3.Controls.Add(UiLayout.Section("Your report"));
            _summary = new WrapLabel("", Theme.Font(10f), Theme.Text) { Margin = Theme.P(0, 0, 0, 8) };
            step3.Controls.Add(_summary);
            _stepPanels[2] = step3;

            foreach (Control panel in _stepPanels)
            {
                _wizard.Controls.Add(panel);
            }

            // ---- Error line and navigation -----------------------------------------------------
            _error = Theme.Label("", Theme.Font(9.5f), Theme.Danger);
            _error.Margin = Theme.P(0, 4, 0, 4);
            _wizard.Controls.Add(_error);

            Panel nav = new Panel { Margin = Theme.P(0, 12, 0, 8), BackColor = Color.Transparent };
            _next = Theme.Button("Next", Theme.ButtonKind.Primary);
            nav.Height = _next.Height + Theme.S(8);
            _next.Dock = DockStyle.Right;
            _next.Width = Theme.S(170);
            _next.Click += delegate { GoNext(); };
            _back = Theme.Button("Back", Theme.ButtonKind.Secondary);
            _back.Dock = DockStyle.Left;
            _back.Width = Theme.S(110);
            _back.Click += delegate { ShowStep(_step - 1); };
            nav.Controls.Add(_back);
            nav.Controls.Add(_next);
            _wizard.Controls.Add(nav);

            // ---- Confirmation -------------------------------------------------------------------
            VStack done;
            _doneCard = UiLayout.StackCard(out done);
            _doneCard.Padding = Theme.P(36, 32, 36, 32);
            _doneCard.AccentColour = Theme.Success;
            _doneCard.Visible = false;

            Label tick = new Label
            {
                Text = Theme.Icons.Check,
                Font = Theme.IconFont(24f),
                ForeColor = Theme.Success,
                Height = Theme.S(56),
                TextAlign = ContentAlignment.MiddleLeft
            };
            done.Controls.Add(tick);
            done.Controls.Add(Theme.Heading("Thank you. Your report was sent."));
            _doneReference = Theme.Label("", Theme.SemiBold(13f), Theme.Navy);
            _doneReference.Margin = Theme.P(0, 4, 0, 8);
            done.Controls.Add(_doneReference);
            _doneCode = Theme.Label("", Theme.SemiBold(13f), Theme.Danger);
            _doneCode.Margin = Theme.P(0, 0, 0, 8);
            done.Controls.Add(_doneCode);
            _doneText = new WrapLabel("", Theme.Font(10.5f), Theme.Muted) { Margin = Theme.P(0, 0, 0, 20) };
            done.Controls.Add(_doneText);

            HStack doneButtons = new HStack { Height = Theme.S(46) };
            Button track = Theme.Button("Go to My Reports", Theme.ButtonKind.Primary);
            track.Width = Theme.S(190);
            track.Margin = Theme.P(0, 0, 12, 0);
            track.Click += delegate { Navigate(ShellForm.MyReportsKey); };
            Button another = Theme.Button("Report something else", Theme.ButtonKind.Secondary);
            another.Width = Theme.S(220);
            another.Click += delegate
            {
                ResetForm();
                _doneCard.Visible = false;
                _wizardCard.Visible = true;
                _stack.StretchChildren();
            };
            doneButtons.Controls.Add(track);
            doneButtons.Controls.Add(another);
            done.Controls.Add(doneButtons);

            _stack.Controls.Add(_wizardCard);
            _stack.Controls.Add(_doneCard);
            Controls.Add(_stack);

            ResetForm();
        }

        private static VStack StepPanel()
        {
            return new VStack { AutoScroll = false, BackColor = Theme.Surface, Margin = Padding.Empty, Height = Theme.S(10) };
        }

        private static Label Question(string text)
        {
            Label label = Theme.Label(text, Theme.SemiBold(13f), Theme.Text);
            label.Margin = Theme.P(0, 0, 0, 10);
            return label;
        }

        // ---- Step handling ----------------------------------------------------------------------

        private void ShowStep(int step)
        {
            if (step < 0 || step > 2) return;
            _step = step;
            _error.Text = "";
            _steps.Current = step;

            for (int i = 0; i < _stepPanels.Length; i++)
            {
                _stepPanels[i].Visible = i == step;
            }

            _back.Visible = step > 0;
            _next.Text = step == 2 ? "Submit report" : "Next";
            Theme.StyleButton(_next, step == 2 ? Theme.ButtonKind.Gold : Theme.ButtonKind.Primary);

            if (step == 2) UpdateSummary();
            Relayout();

            if (step == 1) _description.Focus();
        }

        /// <summary>Sizes the visible step and the card around it.</summary>
        private void Relayout()
        {
            _wizard.StretchChildren();
            foreach (Control panel in _stepPanels)
            {
                VStack stack = (VStack)panel;
                stack.StretchChildren();
                int height = 0;
                foreach (Control child in stack.Controls)
                {
                    if (child.Visible) height += child.Height + child.Margin.Vertical;
                }
                stack.Height = height;
            }
            UiLayout.FitCard(_wizardCard, _wizard);
            _wizardCard.Height += Theme.S(24); // room for the rounded corners so Next/Submit is never cut off
            _stack.StretchChildren();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (_stepPanels[2] != null) Relayout();
        }

        private void GoNext()
        {
            if (_step == 0)
            {
                if (SelectedType == null)
                {
                    _error.Text = IsIssue ? "Please choose what the issue is about." : "Please choose the type of incident.";
                    return;
                }
                if (!IsIssue && _location.SelectedIndex <= 0)
                {
                    _error.Text = "Please choose where it happened (or \"Not sure / other\").";
                    _location.Focus();
                    return;
                }
                ShowStep(1);
            }
            else if (_step == 1)
            {
                if (_description.Value.Trim().Length < MinDescription)
                {
                    _error.Text = "Please describe what happened (at least " + MinDescription + " characters).";
                    _description.Focus();
                    return;
                }
                ShowStep(2);
            }
            else
            {
                Submit();
            }
        }

        private void UpdateCounter()
        {
            int length = _description.Value.Trim().Length;
            _counter.Text = length + " / " + MaxDescription;
            _counter.ForeColor = length > 0 && length < MinDescription ? Theme.Warning : Theme.Muted;
        }

        private void UpdateSummary()
        {
            string description = _description.Value.Trim();
            if (description.Length > 180) description = description.Substring(0, 180) + "...";
            _summary.Text = SelectedType + "  \u00B7  " + RouteName + "  \u00B7  " + _date.Value.ToString("d MMMM yyyy") + "  \u00B7  " +
                            SelectedLocation + "\n" + description;
        }

        private string SelectedLocation
        {
            get { return !IsIssue && _location.SelectedIndex > 0 ? _location.SelectedItem.ToString() : IncidentLocations.NotSure; }
        }

        private bool IsIssue
        {
            get { return _kindIssue.Checked; }
        }

        private string SelectedType
        {
            get { return IsIssue ? _issue.Selected : _type.Selected; }
        }

        /// <summary>Who will handle it, e.g. "Protection Services" or "SRC Academic Affairs Officer".</summary>
        private string RouteName
        {
            get { return SelectedType == null ? "" : Routing.For(SelectedType, Session.CurrentUser).Name; }
        }

        private void KindChanged()
        {
            if (_issue == null || _type == null || _whereField == null) return;
            _type.Visible = !IsIssue;
            _issue.Visible = IsIssue;
            _typeQuestion.Text = IsIssue ? "What is the issue about?" : "What kind of incident was it?";
            _whereField.Visible = !IsIssue;
            _whenWhere.ColumnStyles[1].Width = IsIssue ? 0f : 50f;
            _whenWhere.ColumnStyles[0].Width = IsIssue ? 100f : 50f;
            _error.Text = "";
            UpdateRouteHint();
            Relayout();
        }

        private void UpdateRouteHint()
        {
            if (_routeHint == null) return;
            if (SelectedType == null)
            {
                _routeHint.Text = IsIssue
                    ? "Each issue goes straight to the SRC officer responsible for it."
                    : "Each incident goes straight to the university unit that deals with it.";
                _routeHint.ForeColor = Theme.Muted;
            }
            else
            {
                string help = IsIssue ? IssueCategories.Describe(SelectedType) : "";
                _routeHint.Text = (help.Length > 0 ? help + ".  " : "") + "This goes to: " + RouteName + ".";
                _routeHint.ForeColor = Theme.Info;
            }
            _routeHint.FitHeight();
        }

        private void ResetForm()
        {
            _type.Selected = null;
            _issue.Selected = null;
            _kindSafety.Checked = true;
            _date.Value = DateTime.Today;
            _location.SelectedIndex = 0;
            _description.Value = string.Empty;
            _identified.Checked = true;
            UpdateCounter();
            UpdateRouteHint();
            ShowStep(0);
        }

        private void Submit()
        {
            bool anonymous = _anonymous.Checked;
            Incident incident;
            Cursor = Cursors.WaitCursor;
            _next.Enabled = false;
            try
            {
                incident = IncidentService.Report(SelectedType, _description.Value.Trim(), _date.Value,
                    SelectedLocation, anonymous, Session.CurrentUser.UserId);
            }
            catch (Exception ex)
            {
                Ui.Error(this, "send your report", ex);
                return;
            }
            finally
            {
                Cursor = Cursors.Default;
                _next.Enabled = true;
            }

            _doneReference.Text = "Reference number: " + incident.IncidentId;
            _doneCode.Text = anonymous ? "Tracking code: " + incident.TrackingCode : "";
            _doneCode.Visible = anonymous;
            _doneText.Text = anonymous
                ? "Your report is anonymous: your name and student number were not saved. Write down the reference number " +
                  "AND the tracking code. You'll need both to follow up under My Reports > Track an anonymous report. " +
                  "This code won't be shown again."
                : "It has gone to " + Routing.HandlerName(incident) + ". They may contact you, and you can follow its progress under My Reports.";
            _wizardCard.Visible = false;
            _doneCard.Visible = true;
            _stack.StretchChildren();

            VStack done = (VStack)_doneCard.Controls[0];
            done.StretchChildren();
            UiLayout.FitCard(_doneCard, done);
            Toast.Success(this, incident.IncidentId + " sent to " + Routing.HandlerName(incident));
        }
    }
}
