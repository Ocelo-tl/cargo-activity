using System;
using System.Collections.Generic;

namespace CargoActivity
{
    internal sealed class GameSession
    {
        public DateTime LocalStart { get; set; }
        public double Seconds { get; set; }

        public DateTime EndLocal
        {
            get { return LocalStart.AddSeconds(Seconds); }
        }
    }

    internal sealed class ActivitySummary
    {
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public double[] Minutes { get; set; }

        public double TotalMinutes { get; set; }
        public int ActiveDays { get; set; }
        public int TotalDays { get; set; }
        public double AverageMinutes { get; set; }

        public double MostActiveMinutes { get; set; }
        public DateTime? MostActiveDate { get; set; }

        public int StreakDays { get; set; }
        public int SessionCount { get; set; }
        public DateTime? LastSession { get; set; }

        public double[] PeakMinutesByHour { get; set; }
        public double CurrentWeekMinutes { get; set; }
        public double PreviousWeekMinutes { get; set; }

        public int Scope { get; set; }
        public bool HasGame { get; set; }
    }
}
