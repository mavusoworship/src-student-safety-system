using System;
using System.Collections.Generic;
using System.Linq;
using SRC_Form.Models;

namespace SRC_Form.Services
{
    /// <summary>Numbers for the Statistics page and exports. Never includes names.</summary>
    public class IncidentStats
    {
        public DateTime From { get; set; }
        public string PeriodName { get; set; }
        public List<Incident> Incidents { get; set; }
        public int Total { get; set; }
        public int Resolved { get; set; }
        public int Escalated { get; set; }
        public int Open { get; set; }
        public int Overdue { get; set; }
        public int Anonymous { get; set; }
        public int Sos { get; set; }

        /// <summary>Average hours from report to Solved/Closed, or null if nothing was resolved.</summary>
        public double? AverageHoursToResolve { get; set; }

        public List<KeyValuePair<string, double>> PerMonth { get; set; }
        public List<KeyValuePair<string, double>> ByType { get; set; }
        public List<KeyValuePair<string, double>> ByLocation { get; set; }
        public List<KeyValuePair<string, double>> ByStatus { get; set; }

        /// <summary>Hours to resolve for one incident, or null if not resolved.</summary>
        public Dictionary<string, double> HoursToResolve { get; set; }

        public string ResolvedPercent
        {
            get { return Total == 0 ? "0%" : Math.Round(100.0 * Resolved / Total) + "%"; }
        }

        public string AverageResolveText
        {
            get { return FormatHours(AverageHoursToResolve); }
        }

        public static string FormatHours(double? hours)
        {
            if (!hours.HasValue) return "\u2013";
            if (hours.Value < 1) return "< 1 hour";
            if (hours.Value < 48) return Math.Round(hours.Value) + " hours";
            return Math.Round(hours.Value / 24, 1) + " days";
        }
    }

    public static class StatisticsService
    {
        public static readonly string[] Periods = { "Last 30 days", "Last 3 months", "Last 12 months", "All time" };

        public static DateTime PeriodStart(string period)
        {
            DateTime today = DateTime.Today;
            switch (period)
            {
                case "Last 30 days": return today.AddDays(-30);
                case "Last 3 months": return today.AddMonths(-3);
                case "Last 12 months": return today.AddMonths(-12);
                default: return DateTime.MinValue;
            }
        }

        public static IncidentStats Calculate(string period)
        {
            DateTime from = PeriodStart(period);
            List<Incident> incidents = IncidentService.GetVisibleTo(Session.CurrentUser).Where(i => i.ReportedAt >= from).ToList();
            List<IncidentReview> reviews = IncidentService.GetAllReviews();

            // First time each incident was marked Solved or Closed (for incidents saved before ResolvedAt existed).
            Dictionary<string, DateTime> firstResolved = new Dictionary<string, DateTime>();
            foreach (IncidentReview review in reviews)
            {
                if (review.Status != IncidentStatus.Solved && review.Status != IncidentStatus.Closed) continue;
                DateTime existing;
                if (!firstResolved.TryGetValue(review.IncidentId, out existing) || review.ReviewedAt < existing)
                {
                    firstResolved[review.IncidentId] = review.ReviewedAt;
                }
            }

            Dictionary<string, double> hours = new Dictionary<string, double>();
            foreach (Incident incident in incidents)
            {
                if (!incident.IsFinished) continue;
                DateTime resolved;
                if (incident.ResolvedAt.HasValue) resolved = incident.ResolvedAt.Value;
                else if (!firstResolved.TryGetValue(incident.IncidentId, out resolved)) continue;
                hours[incident.IncidentId] = Math.Max(0, (resolved - incident.ReportedAt).TotalHours);
            }

            IncidentStats stats = new IncidentStats
            {
                From = from,
                PeriodName = period,
                Incidents = incidents,
                Total = incidents.Count,
                Resolved = incidents.Count(i => i.IsFinished),
                Escalated = incidents.Count(i => i.IsEscalated),
                Open = incidents.Count(i => !i.IsFinished),
                Overdue = incidents.Count(i => i.IsOverdue),
                Anonymous = incidents.Count(i => i.IsAnonymous),
                Sos = incidents.Count(i => i.IsSos),
                AverageHoursToResolve = hours.Count == 0 ? (double?)null : hours.Values.Average(),
                HoursToResolve = hours
            };

            // Per month: the months in the period (at most the last 12).
            DateTime firstMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-11);
            if (from > firstMonth) firstMonth = new DateTime(from.Year, from.Month, 1);
            stats.PerMonth = new List<KeyValuePair<string, double>>();
            for (DateTime month = firstMonth; month <= DateTime.Today; month = month.AddMonths(1))
            {
                DateTime m = month;
                int count = incidents.Count(i => i.ReportedAt.Year == m.Year && i.ReportedAt.Month == m.Month);
                stats.PerMonth.Add(new KeyValuePair<string, double>(m.ToString("MMM"), count));
            }

            stats.ByType = Group(incidents, i => i.IsSos ? "SOS" : i.IncidentType);
            stats.ByLocation = Group(incidents, i => string.IsNullOrEmpty(i.Location) ? "Not recorded" : i.Location);
            stats.ByStatus = IncidentStatus.All
                .Select(s => new KeyValuePair<string, double>(s, incidents.Count(i => i.Status == s)))
                .ToList();
            return stats;
        }

        private static List<KeyValuePair<string, double>> Group(List<Incident> incidents, Func<Incident, string> key)
        {
            return incidents.GroupBy(key)
                .Select(g => new KeyValuePair<string, double>(g.Key ?? "Other", g.Count()))
                .OrderByDescending(p => p.Value)
                .ToList();
        }
    }
}
