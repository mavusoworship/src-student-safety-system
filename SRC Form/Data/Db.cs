using System;
using System.Configuration;
using MongoDB.Bson;
using MongoDB.Driver;
using SRC_Form.Models;

namespace SRC_Form.Data
{
    /// <summary>
    /// Central access point to the MongoDB database.
    /// The connection string and database name come from App.config.
    /// </summary>
    public static class Db
    {
        private static IMongoDatabase _database;
        private static readonly object Sync = new object();

        public static IMongoDatabase Database
        {
            get
            {
                if (_database == null)
                {
                    lock (Sync)
                    {
                        if (_database == null)
                        {
                            _database = Connect();
                        }
                    }
                }
                return _database;
            }
        }

        public static IMongoCollection<User> Users
        {
            get { return Database.GetCollection<User>("users"); }
        }

        public static IMongoCollection<Incident> Incidents
        {
            get { return Database.GetCollection<Incident>("incidents"); }
        }

        public static IMongoCollection<IncidentReview> IncidentReviews
        {
            get { return Database.GetCollection<IncidentReview>("incidentReviews"); }
        }

        public static IMongoCollection<Alert> Alerts
        {
            get { return Database.GetCollection<Alert>("alerts"); }
        }

        public static IMongoCollection<Consent> Consents
        {
            get { return Database.GetCollection<Consent>("consents"); }
        }

        public static IMongoCollection<Notification> Notifications
        {
            get { return Database.GetCollection<Notification>("notifications"); }
        }

        public static IMongoCollection<Message> Messages
        {
            get { return Database.GetCollection<Message>("messages"); }
        }

        public static IMongoCollection<AuditEntry> AuditLog
        {
            get { return Database.GetCollection<AuditEntry>("auditLog"); }
        }

        private static IMongoDatabase Connect()
        {
            ConnectionStringSettings setting = ConfigurationManager.ConnectionStrings["EzweniComms"];
            string connectionString = setting != null && !string.IsNullOrWhiteSpace(setting.ConnectionString)
                ? setting.ConnectionString
                : "mongodb://localhost:27017";

            string databaseName = ConfigurationManager.AppSettings["DatabaseName"];
            if (string.IsNullOrWhiteSpace(databaseName))
            {
                databaseName = "EzweniComms";
            }

            MongoClientSettings settings = MongoClientSettings.FromConnectionString(connectionString);
            // Fail fast (5 s instead of the default 30 s) when MongoDB is not running.
            settings.ServerSelectionTimeout = TimeSpan.FromSeconds(5);
            settings.ConnectTimeout = TimeSpan.FromSeconds(5);

            MongoClient client = new MongoClient(settings);
            return client.GetDatabase(databaseName);
        }

        /// <summary>
        /// Checks that MongoDB can be reached and creates the indexes the app relies on.
        /// Returns false (with a readable message) instead of throwing.
        /// </summary>
        public static bool TryInitialise(out string error)
        {
            try
            {
                Database.RunCommand<BsonDocument>(new BsonDocument("ping", 1));
                EnsureIndexes();
                error = null;
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private static void EnsureIndexes()
        {
            // One account per e-mail address.
            Users.Indexes.CreateOne(new CreateIndexModel<User>(
                Builders<User>.IndexKeys.Ascending(u => u.Email),
                new CreateIndexOptions { Unique = true, Name = "ux_email" }));

            Incidents.Indexes.CreateOne(new CreateIndexModel<Incident>(
                Builders<Incident>.IndexKeys.Descending(i => i.ReportedAt),
                new CreateIndexOptions { Name = "ix_reportedAt" }));

            IncidentReviews.Indexes.CreateOne(new CreateIndexModel<IncidentReview>(
                Builders<IncidentReview>.IndexKeys.Ascending(r => r.IncidentId),
                new CreateIndexOptions { Name = "ix_incidentId" }));

            AuditLog.Indexes.CreateOne(new CreateIndexModel<AuditEntry>(
                Builders<AuditEntry>.IndexKeys.Descending(a => a.At),
                new CreateIndexOptions { Name = "ix_at" }));

            Messages.Indexes.CreateOne(new CreateIndexModel<Message>(
                Builders<Message>.IndexKeys.Ascending(m => m.ThreadId).Ascending(m => m.SentAt),
                new CreateIndexOptions { Name = "ix_thread" }));

            Notifications.Indexes.CreateOne(new CreateIndexModel<Notification>(
                Builders<Notification>.IndexKeys.Descending(n => n.CreatedAt),
                new CreateIndexOptions { Name = "ix_createdAt" }));

            Consents.Indexes.CreateOne(new CreateIndexModel<Consent>(
                Builders<Consent>.IndexKeys.Ascending(c => c.UserId),
                new CreateIndexOptions { Unique = true, Name = "ux_userId" }));
        }

        /// <summary>
        /// Generates readable sequential IDs such as INC-00001 using a "counters" collection.
        /// The $inc update is atomic, so two users can never get the same number.
        /// </summary>
        public static string NextId(string prefix)
        {
            IMongoCollection<BsonDocument> counters = Database.GetCollection<BsonDocument>("counters");
            BsonDocument counter = counters.FindOneAndUpdate(
                Builders<BsonDocument>.Filter.Eq("_id", prefix),
                Builders<BsonDocument>.Update.Inc("seq", 1),
                new FindOneAndUpdateOptions<BsonDocument>
                {
                    IsUpsert = true,
                    ReturnDocument = ReturnDocument.After
                });

            return prefix + "-" + counter["seq"].ToInt32().ToString("D5");
        }
    }
}
