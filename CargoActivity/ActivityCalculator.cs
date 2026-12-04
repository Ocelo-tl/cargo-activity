using System;
using System.Collections.Generic;

namespace CargoActivity
{
    internal static class ActivityCalculator
    {
        public static ActivitySummary Build(
            List<GameSession> sessions,
            int rangeDays,
            int scope,
            bool hasGame,
            DateTime now)
        {
            if (rangeDays < 1)
            {
                rangeDays = 1;
            }

            var today = now.Date;
            var start = today.AddDays(-(rangeDays - 1));

            var byDay = new Dictionary<DateTime, double>();
            var peaks = new double[24];
            var sessionCount = 0;
            DateTime? lastSession = null;

            foreach (var session in sessions)
            {
                var sessionStart = session.LocalStart;
                var sessionEnd = session.EndLocal;

                if (sessionEnd < start || sessionStart >= today.AddDays(1))
                {
                    continue;
                }

                AddToDays(byDay, session, start, today.AddDays(1));

                if (sessionCount < int.MaxValue)
                {
                    sessionCount++;
                }

                if (sessionStart >= start && sessionStart < today.AddDays(1))
                {
                    peaks[sessionStart.Hour] += session.Seconds / 60.0;
                }

                if (lastSession == null || sessionStart > lastSession.Value)
                {
                    lastSession = sessionStart;
                }
            }

            var minutes = new double[rangeDays];
            var activeDays = 0;
            var total = 0.0;
            var mostActive = 0.0;
            DateTime? mostActiveDate = null;

            for (var i = 0; i < rangeDays; i++)
            {
                var day = start.AddDays(i);
                double value;
                byDay.TryGetValue(day, out value);
                minutes[i] = value;
                total += value;

                if (value > 0.5)
                {
                    activeDays++;
                }

                if (value > mostActive)
                {
                    mostActive = value;
                    mostActiveDate = day;
                }
            }

            var mondayOffset = ((int)today.DayOfWeek + 6) % 7;
            var currentMonday = today.AddDays(-mondayOffset);
            var previousMonday = currentMonday.AddDays(-7);

            var currentWeek = SumRange(byDay, currentMonday, today);
            var previousWeek = SumRange(byDay, previousMonday, currentMonday.AddDays(-1));

            return new ActivitySummary
            {
                StartDate = start,
                EndDate = today,
                Minutes = minutes,
                TotalMinutes = total,
                ActiveDays = activeDays,
                TotalDays = rangeDays,
                AverageMinutes = activeDays > 0 ? total / activeDays : 0,
                MostActiveMinutes = mostActive,
                MostActiveDate = mostActiveDate,
                StreakDays = CountStreak(byDay, start, today),
                SessionCount = sessionCount,
                LastSession = lastSession,
                PeakMinutesByHour = peaks,
                CurrentWeekMinutes = currentWeek,
                PreviousWeekMinutes = previousWeek,
                Scope = scope,
                HasGame = hasGame
            };
        }

        private static void AddToDays(
            Dictionary<DateTime, double> byDay,
            GameSession session,
            DateTime rangeStart,
            DateTime rangeEnd)
        {
            var cursor = session.LocalStart;
            var remaining = session.Seconds;

            // Guard against pathological data that would loop forever.
            var guard = 0;

            while (remaining > 0.5 && guard++ < 64)
            {
                if (cursor >= rangeEnd)
                {
                    break;
                }

                var dayEnd = cursor.Date.AddDays(1);
                var available = (dayEnd - cursor).TotalSeconds;
                if (available <= 0)
                {
                    cursor = dayEnd;
                    continue;
                }

                var chunk = Math.Min(remaining, available);
                var day = cursor.Date;

                if (day >= rangeStart && day < rangeEnd)
                {
                    double current;
                    byDay.TryGetValue(day, out current);
                    byDay[day] = current + chunk / 60.0;
                }

                remaining -= chunk;
                cursor = dayEnd;
            }
        }

        private static double SumRange(Dictionary<DateTime, double> byDay, DateTime from, DateTime to)
        {
            var total = 0.0;
            for (var day = from; day <= to; day = day.AddDays(1))
            {
                double value;
                if (byDay.TryGetValue(day, out value))
                {
                    total += value;
                }
            }

            return total;
        }

        private static int CountStreak(Dictionary<DateTime, double> byDay, DateTime rangeStart, DateTime today)
        {
            var cursor = today;
            double todayValue;
            byDay.TryGetValue(cursor, out todayValue);

            if (todayValue <= 0.5)
            {
                cursor = cursor.AddDays(-1);
            }

            var streak = 0;
            while (cursor >= rangeStart)
            {
                double value;
                byDay.TryGetValue(cursor, out value);
                if (value <= 0.5)
                {
                    break;
                }

                streak++;
                cursor = cursor.AddDays(-1);
            }

            return streak;
        }
    }
}
