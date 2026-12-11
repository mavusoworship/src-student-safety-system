# SRC Student Safety Management System

**University of Fort Hare · Group 17 (Ezweni Comms) · 2025–2026**

A Windows desktop app (C# WinForms, .NET Framework 4.7.2, MongoDB) that helps students report safety incidents and student issues, and helps the SRC and the university's support units handle them.

> **Demo project.** The demo accounts, names, emails, phone numbers and office hours in this repository are made up for testing (the emails use the reserved `.example` domain and the office numbers use 555). The national emergency numbers (SAPS 10111, 112, GBV Command Centre 0800 428 428, SADAG 0800 567 567) are real.

---

## Contents

1. [Screenshots](#screenshots)
2. [How it works](#how-it-works)
3. [Demo logins](#demo-logins)
4. [How to run it](#how-to-run-it)
5. [A quick test](#a-quick-test)
6. [Features](#features)
7. [Project structure](#project-structure)

---

## Screenshots

| Log in | Student dashboard |
|---|---|
| ![Login page with links to office hours, contacts and the help assistant](docs/screenshots/login.png) | ![Student dashboard with the SOS button and quick-action tiles](docs/screenshots/student-dashboard.png) |
| Log in with a student or staff number; office hours, contacts and the help assistant are available before logging in. | The student's home: a large SOS button and tiles for reporting, tracking, messages, alerts and help. |
| **Reporting** | **Messages** |
| ![Report form: choose a safety incident or a student issue](docs/screenshots/report-form.png) | ![A student's conversation about their report](docs/screenshots/messages.png) |
| Three-step report: first choose a safety incident (goes to the university units) or a student issue (goes to the SRC). | Students talk to whoever is handling their report; each conversation shows the department. |

---

## How it works

There are three kinds of people, and two separate sides that never see each other's cases:

| | **SRC** (student body) | **University units** (school staff) |
|---|---|---|
| Handles | **Student issues**: academics, funding & NSFAS, residence, gender, rules & appeals, sport, events | **Safety incidents**: GBV, theft, assault, bullying, emotional distress, HIV stigma, disability access, medical emergencies |
| Receives every new report | The **SRC President** | The **Safety & Support coordinator** |
| Does the work | The SRC officer for each portfolio | The staff in each unit |

### The flow

```
Student reports something
        |
        |-- Student issue -------> SRC President
        |                            1. chooses the department (any SRC portfolio)
        |                            2. chooses a person in it, or the whole department
        |                                 -> that person / department handles it
        |
        '-- Safety incident -----> Safety & Support coordinator
                                     1. chooses the unit
                                     2. chooses a person in it, or the whole unit
                                          -> that person / unit handles it

SOS button ----------------------> every Protection Services officer at once (emergency)
```

- **Report → assign → handle.** Only the President and the coordinator assign work. Everyone else sees only the cases given to them.
- **Suggested department.** Each type of report has a suggested department (below), already selected when assigning.
- **Workload.** When assigning, each person is shown with how many open cases they already have. The "Team workload" tile shows everyone's open and overdue cases.
- **Hand back.** If a case went to the wrong department, the person working on it clicks **Hand back** with a reason, and it returns to the President / coordinator.
- **Overdue.** A case with no update for 24 hours is passed back up to the President / coordinator.
- **Nobody handles their own report.** It never appears in their own Cases list.
- **Anonymous reports** store no name or student number. The student gets a reference number and a secret tracking code to follow the report and chat with the handlers.

### Suggested departments

| Safety incident | Unit |
|---|---|
| GBV / sexual assault, Sexual harassment | GBV Prevention & Gender Diversity Office |
| Theft, Assault, Vandalism, Suspicious Activity, SOS, Other | Protection Services |
| Bullying, Emotional distress | Student Counselling Unit (SCU) |
| HIV stigma | HIV & AIDS Unit |
| Disability access | Disability Unit |
| Medical Emergency | Health Care Centre |

| Student issue | SRC portfolio |
|---|---|
| Academics | Academic Affairs Officer |
| Funding & NSFAS, Clinic/transport/food | Student Services Officer |
| Residence | Residence Officer |
| Gender & discrimination | Transformation & Gender Officer |
| Rules, appeals & discipline | Legal & Constitutional Affairs Officer |
| Sport & societies | Sports & Culture Officer |
| Events & projects | Projects & Entertainment Officer |
| Other issue | Secretary General |

### Accounts

- New accounts are students. Someone can ask for **SRC** or **staff** access when registering.
- SRC requests are approved by an SRC member, who gives the person their **position**.
- Staff requests are approved by the **coordinator**, who places the person in a **unit**.
- The SRC manages students and SRC accounts; the coordinator manages university staff.

---

## Demo logins

The demo accounts are created automatically the first time the app starts (MongoDB must be running).

**Password for every demo account: `Demo2026`**

### SRC

| Login | Name | Role |
|---|---|---|
| **SRC001** | Lwazi Ndlela | **SRC President**: receives and assigns every student issue |
| SRC002 | Ayanda Qwabe | Academic Affairs Officer |
| SRC003 | Lithemba Nkosana | Student Services Officer |
| SRC004 | Zintle Mafu | Secretary General |
| SRC005 | Sipho Matyila | Treasurer General |
| SRC006 | Onke Mtshali | Residence Officer |
| SRC007 | Nomvula Dyantyi | Transformation & Gender Officer |
| SRC008 | Siyamthanda Booi | Legal & Constitutional Affairs Officer |
| SRC009 | Luthando Fani | Sports & Culture Officer |
| SRC010 | Khanyisa Mgijima | Projects & Entertainment Officer |

### University units

| Login | Name | Role |
|---|---|---|
| **UNIT001** | Zola Makhaya | **Safety & Support coordinator**: receives and assigns every safety incident |
| UNIT002 | Themba Nqoko | Protection Services (campus security) |
| UNIT003 | Nokuthula Sikade | Student Counselling Unit (SCU) |
| UNIT004 | Busisiwe Hlathi | GBV Prevention & Gender Diversity Office |
| UNIT005 | Mandla Tshangana | HIV & AIDS Unit |
| UNIT006 | Yonela Mdoda | Disability Unit |
| UNIT007 | Sisanda Jacobs | Health Care Centre |

### Students

There is no demo student. Click **Create one** on the login page and register as a **Student**.

---

## How to run it

### 1. Install the tools
1. **Visual Studio 2022** (Community is free) with the **".NET desktop development"** workload.
2. **MongoDB Community Server** ([download](https://www.mongodb.com/try/download/community)). Accept the option to run it as a Windows service. It listens on `mongodb://localhost:27017`, which the app uses by default.
3. Optional: **MongoDB Compass** to look at the saved data.

### 2. Get the code
- **Clone** this repository in Visual Studio (*Git → Clone Repository*), or
- **Download ZIP** from GitHub. Before extracting, right-click the zip → **Properties** → tick **Unblock** → OK. (Otherwise Visual Studio shows "mark of the web" errors.)

### 3. Build and run
1. Open `SRC Form.sln`.
2. **Build → Rebuild Solution** (the MongoDB.Driver NuGet package is restored automatically).
3. Press **Start** (F5).

The database and collections are created automatically. To use MongoDB Atlas instead of a local server, change the connection string in `SRC Form/App.config`.

---

## A quick test

1. Register a **Student** account and log in.
2. Report a **Student issue → Academics**, and a **Safety incident → Bullying**.
3. Log in as **SRC001** → **To assign** → assign the Academics issue to *Academic Affairs Officer → Ayanda Qwabe*.
4. Log in as **UNIT001** → **To assign** → assign the bullying case to *Student Counselling Unit → Nokuthula Sikade*.
5. Log in as **SRC002** and **UNIT003**: each sees only their own case. Update the status and send the student a message.
6. Log in as the student → **My reports**: the updates and messages are there.
7. Press **SOS** as the student, then log in as **UNIT002**: the SOS is shown straight away.

---

## Features

**Students**
- Report a safety incident or a student issue in three steps (with name or anonymously)
- **SOS** button: sends name, phone number and location to campus security
- My reports: status, department, every update and messages
- Track an anonymous report with reference number + tracking code
- Messages with the people handling a report, or the SRC office
- Alerts and urgent notices from the SRC
- **Office hours**, **Contacts** and a **Help assistant** (also on the login page)

**SRC President / coordinator**
- Receive every report on their side, assign by department and person, with workload counts
- Team workload, overdue cases, statistics with Excel/PDF export, audit log
- Approve accounts and give positions / units

**SRC officers / unit staff**
- See and handle the cases given to them; update status, message the student, hand back

**Everyone**
- POPIA consent on first login (can be withdrawn under Profile & Privacy)
- Notification bell, change password, forgot password (temporary password from the SRC / coordinator)

**Help assistant.** Answers common questions offline (reporting, anonymity, tracking, NSFAS, residence, office hours, passwords...), copes with small spelling mistakes, and always gives emergency numbers first for messages about suicide, self-harm or danger.

**Office hours** (demo): Monday to Friday 08:00–16:30, closed for lunch 13:00–14:00, closed on weekends and public holidays. Protection Services is open 24/7. Office details are in `SRC Form/UI/Help.cs` (`CampusOffices`).

---

## Project structure

```
SRC Form/
├── Program.cs              Start-up: theme/DPI setup → Login → POPIA consent → main window (loops on log out)
├── Session.cs              The currently logged-in user
├── UI/                     The look and the windows
│   ├── Theme.cs            Colours (UFH navy and gold), fonts, button styles, high-DPI scaling, logo/icon
│   ├── Controls.cs         Reusable controls: Card, InputBox, Field, Dropdown, NavItem, Pill, StatCard, Banner…
│   ├── Controls2.cs        WrapLabel, ChoiceCard, ListRow, search hints, layout helpers
│   ├── GridStyle.cs        Table styling and coloured status badges
│   ├── Dialogs.cs          Pop-up window base, step indicator, selectable chips
│   ├── Toast.cs            Small pop-up confirmations ("Report submitted")
│   ├── AuthForm.cs         Login + create account window
│   ├── ConsentDialog.cs    POPIA consent window
│   ├── ShellForm.cs        Main window: icon rail, header, page area
│   ├── Tiles.cs            App-style dashboard pieces: welcome header, round action button, tiles
│   ├── Help.cs             Office hours, contacts and the help assistant
│   └── Page.cs             Base class for pages
├── Pages/                  Dashboard, Report, My Reports, Cases, Messages, Alerts, Statistics, Users, Audit, Profile (+ pop-up windows)
├── Models/                 User, Incident, Alert, Message, routing rules (Routing.cs: departments, who sees and assigns what)
├── Data/Db.cs              MongoDB connection, collections, indexes, sequential ID generator
├── Services/               All database logic (users, incidents, messages, alerts, statistics, audit, demo accounts)
├── Helpers/                Password hashing, input validation, message boxes
├── Assets/                 SRC logo (navy and white versions) and the app icon
├── App.config              Connection string and settings
└── app.manifest            Tells Windows the app handles display scaling (sharp text at 125% / 150%)
```

The screens are built in code (not with the Visual Studio drag-and-drop designer), so the whole app shares one consistent theme. To change the look, edit `UI/Theme.cs`.

### MongoDB collections

| Collection | Contents | ID format |
|---|---|---|
| `users` | Accounts (password stored as a salted PBKDF2 hash, never in plain text) | Student/staff number |
| `incidents` | Incident reports, including where it happened, SOS flag, and (anonymous only) a tracking code. Anonymous reports store **no** reporter ID. | `INC-00001` |
| `incidentReviews` | Status updates and review notes for incidents | `MGT-00001` |
| `alerts` | SRC alerts and notices | `ALT-00001` |
| `consents` | POPIA consent records | `POP-00001` |
| `messages` | Chat messages, grouped into conversations per report (`INC-…`) or direct (`DM-<student number>`), with read status for each side | `MSG-00001` |
| `auditLog` | Audit entries: when, who, action, target, details (added only, never changed) | `AUD-00001` |
| `notifications` | Bell notifications, for one user or an audience (everyone / Staff + SRC / SRC only) | `NTF-00001` |
| `counters` | Used internally to generate the sequential IDs above | |

---


## Privacy and security

- Passwords are stored as salted PBKDF2 hashes, never in plain text.
- Anonymous reports store no reporter ID at all.
- Statistics exports contain no names.
- Every important action (viewing, assigning, updating, approving) is written to the audit log.
- Before real use: replace the demo office details, change or remove the demo accounts (`SRC Form/Services/DemoData.cs`), and point `App.config` at the real database.
