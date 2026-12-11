using System;
using System.Collections.Generic;
using MongoDB.Driver;
using SRC_Form.Data;
using SRC_Form.Helpers;
using SRC_Form.Models;

namespace SRC_Form.Services
{
    /// <summary>
    /// A small set of demo accounts to try the system with. The names, emails and phone numbers are made up
    /// (the emails use the reserved ".example" domain, so they can never reach a real inbox).
    /// All demo accounts use the password in DemoPassword.
    ///
    /// Demo accounts from older versions that are no longer in this list are removed (only accounts marked
    /// IsDemo; other accounts are never removed), and any cases they were working on become unassigned.
    /// Logins: SRC001-SRC010 (one per SRC portfolio) and UNIT001-UNIT007 (coordinator + one per unit). Students use their own accounts.
    /// </summary>
    public static class DemoData
    {
        public const string DemoPassword = "Demo2026";
        public const string EmailDomain = "@ufh-demo.example";

        private class Person
        {
            public string Id;
            public string First;
            public string Last;
            public string Email;
            public string Role;
            public string Position;
            public string Unit;
            public bool Coordinator;
        }

        private static readonly Person[] People =
        {
            // SRC: the President receives every student issue and assigns it to an officer.
            new Person { Id = "SRC001", First = "Lwazi", Last = "Ndlela", Email = "src.president" + EmailDomain, Role = Roles.Src, Position = SrcPositions.President },
            new Person { Id = "SRC002", First = "Ayanda", Last = "Qwabe", Email = "src.academic" + EmailDomain, Role = Roles.Src, Position = SrcPositions.Academic },
            new Person { Id = "SRC003", First = "Lithemba", Last = "Nkosana", Email = "src.studentservices" + EmailDomain, Role = Roles.Src, Position = SrcPositions.StudentServices },
            new Person { Id = "SRC004", First = "Zintle", Last = "Mafu", Email = "src.secgen" + EmailDomain, Role = Roles.Src, Position = SrcPositions.SecretaryGeneral },
            new Person { Id = "SRC005", First = "Sipho", Last = "Matyila", Email = "src.treasurer" + EmailDomain, Role = Roles.Src, Position = SrcPositions.Treasurer },
            new Person { Id = "SRC006", First = "Onke", Last = "Mtshali", Email = "src.residence" + EmailDomain, Role = Roles.Src, Position = SrcPositions.Residence },
            new Person { Id = "SRC007", First = "Nomvula", Last = "Dyantyi", Email = "src.gender" + EmailDomain, Role = Roles.Src, Position = SrcPositions.Gender },
            new Person { Id = "SRC008", First = "Siyamthanda", Last = "Booi", Email = "src.legal" + EmailDomain, Role = Roles.Src, Position = SrcPositions.Legal },
            new Person { Id = "SRC009", First = "Luthando", Last = "Fani", Email = "src.sports" + EmailDomain, Role = Roles.Src, Position = SrcPositions.Sports },
            new Person { Id = "SRC010", First = "Khanyisa", Last = "Mgijima", Email = "src.projects" + EmailDomain, Role = Roles.Src, Position = SrcPositions.Projects },

            // University units: the coordinator receives every safety incident and assigns it to a staff member.
            new Person { Id = "UNIT001", First = "Zola", Last = "Makhaya", Email = "safety.coordinator" + EmailDomain, Role = Roles.Staff, Unit = Units.Protection, Coordinator = true },
            new Person { Id = "UNIT002", First = "Themba", Last = "Nqoko", Email = "protection" + EmailDomain, Role = Roles.Staff, Unit = Units.Protection },
            new Person { Id = "UNIT003", First = "Nokuthula", Last = "Sikade", Email = "scu" + EmailDomain, Role = Roles.Staff, Unit = Units.Counselling },
            new Person { Id = "UNIT004", First = "Busisiwe", Last = "Hlathi", Email = "gbv.office" + EmailDomain, Role = Roles.Staff, Unit = Units.Gbv },
            new Person { Id = "UNIT005", First = "Mandla", Last = "Tshangana", Email = "hivaids" + EmailDomain, Role = Roles.Staff, Unit = Units.Hiv },
            new Person { Id = "UNIT006", First = "Yonela", Last = "Mdoda", Email = "disability" + EmailDomain, Role = Roles.Staff, Unit = Units.Disability },
            new Person { Id = "UNIT007", First = "Sisanda", Last = "Jacobs", Email = "healthcare" + EmailDomain, Role = Roles.Staff, Unit = Units.Health }
        };

        /// <summary>Creates any missing demo accounts, removes old ones and routes older reports. Safe to run at every start.</summary>
        public static void Ensure()
        {
            HashSet<string> keep = new HashSet<string>();
            foreach (Person person in People) keep.Add(person.Id);

            // Remove demo accounts from older versions (many logins) that are no longer used.
            foreach (User old in Db.Users.Find(u => u.IsDemo).ToList())
            {
                if (keep.Contains(old.UserId)) continue;
                string id = old.UserId;
                Db.Incidents.UpdateMany(i => i.AssignedTo == id, Builders<Incident>.Update
                    .Set(i => i.AssignedTo, (string)null)
                    .Set(i => i.AssignedToName, (string)null));
                Db.Users.DeleteOne(u => u.UserId == id && u.IsDemo);
            }

            string hash = PasswordHasher.Hash(DemoPassword);
            int number = 100;
            foreach (Person person in People)
            {
                number++;
                string id = person.Id;
                User existing = Db.Users.Find(u => u.UserId == id).FirstOrDefault();
                if (existing != null)
                {
                    // Keep the account in line with this version (positions, units, coordinator).
                    UpdateDefinition<User> update = Builders<User>.Update
                        .Set(u => u.Role, person.Role)
                        .Set(u => u.Position, person.Position)
                        .Set(u => u.Unit, person.Unit)
                        .Set(u => u.IsCoordinator, person.Coordinator)
                        .Set(u => u.RequestedRole, (string)null);
                    if (!existing.IsDemo)
                    {
                        // An earlier account with this login (e.g. the first SRC001) becomes the demo account
                        // once, with the demo password. After that its password is left alone.
                        update = update
                            .Set(u => u.IsDemo, true)
                            .Set(u => u.PasswordHash, hash)
                            .Set(u => u.MustChangePassword, false);
                    }
                    Db.Users.UpdateOne(u => u.UserId == id, update);
                    continue;
                }
                string email = person.Email;
                if (Db.Users.CountDocuments(u => u.Email == email) > 0) email = id.ToLowerInvariant() + EmailDomain;

                DateTime now = DateTime.Now;
                User user = new User
                {
                    UserId = person.Id,
                    FirstName = person.First,
                    LastName = person.Last,
                    Email = email,
                    PhoneNumber = "0600000" + number.ToString("000"),
                    PasswordHash = hash,
                    Role = person.Role,
                    Position = person.Position,
                    Unit = person.Unit,
                    IsCoordinator = person.Coordinator,
                    IsDemo = true,
                    CreatedAt = now
                };
                if (person.Role != Roles.Student)
                {
                    user.RequestDecision = RequestDecisions.Approved;
                    user.DecidedRole = person.Role;
                    user.DecidedBy = "(demo account)";
                    user.DecidedAt = now;
                }
                try
                {
                    Db.Users.InsertOne(user);
                }
                catch (MongoWriteException)
                {
                    // Another copy of the app created it at the same moment.
                }
            }

            IncidentService.RouteOldReports();
        }
    }
}
