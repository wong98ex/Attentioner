using System;
using System.Collections.Generic;

namespace AttentionerLock
{
    internal static class FocusSummaryCalculator
    {
        public static FocusSummary Calculate(List<FocusSessionRecord> records, DateTime nowLocal)
        {
            var summary = new FocusSummary();
            if (records == null || records.Count == 0)
            {
                return summary;
            }

            var today = nowLocal.Date;
            var weekStart = GetWeekStart(today);
            var nextWeekStart = weekStart.AddDays(7);
            var monthStart = new DateTime(nowLocal.Year, nowLocal.Month, 1);
            var nextMonthStart = monthStart.AddMonths(1);
            var yearStart = new DateTime(nowLocal.Year, 1, 1);
            var nextYearStart = yearStart.AddYears(1);

            var dayTotals = new Dictionary<string, double>(StringComparer.Ordinal);
            var weekTotals = new Dictionary<string, double>(StringComparer.Ordinal);
            var monthTotals = new Dictionary<string, double>(StringComparer.Ordinal);

            foreach (var record in records)
            {
                if (record == null)
                {
                    continue;
                }

                var minutes = NormalizeMinutes(record);
                if (minutes <= 0)
                {
                    continue;
                }

                var timestamp = GetReferenceTime(record);
                var date = timestamp.Date;

                if (date == today)
                {
                    summary.TodayMinutes += minutes;
                }

                if (date >= weekStart && date < nextWeekStart)
                {
                    summary.WeekMinutes += minutes;
                }

                if (timestamp >= monthStart && timestamp < nextMonthStart)
                {
                    summary.MonthMinutes += minutes;
                }

                if (timestamp >= yearStart && timestamp < nextYearStart)
                {
                    summary.YearMinutes += minutes;
                }

                if (minutes > summary.MaxSingleMinutes)
                {
                    summary.MaxSingleMinutes = minutes;
                }

                var dayKey = date.ToString("yyyy-MM-dd");
                var weekKey = GetWeekStart(date).ToString("yyyy-MM-dd");
                var monthKey = timestamp.ToString("yyyy-MM");

                Accumulate(dayTotals, dayKey, minutes);
                Accumulate(weekTotals, weekKey, minutes);
                Accumulate(monthTotals, monthKey, minutes);
            }

            summary.MaxDayMinutes = GetMaxValue(dayTotals);
            summary.MaxWeekMinutes = GetMaxValue(weekTotals);
            summary.MaxMonthMinutes = GetMaxValue(monthTotals);

            return summary;
        }

        public static Dictionary<DateTime, double> CalculateDailyTotals(List<FocusSessionRecord> records)
        {
            var totals = new Dictionary<DateTime, double>();
            if (records == null || records.Count == 0)
            {
                return totals;
            }

            foreach (var record in records)
            {
                if (record == null)
                {
                    continue;
                }

                var minutes = NormalizeMinutes(record);
                if (minutes <= 0)
                {
                    continue;
                }

                var timestamp = GetReferenceTime(record);
                if (timestamp == DateTime.MinValue)
                {
                    continue;
                }

                var date = timestamp.Date;
                double existing;
                if (totals.TryGetValue(date, out existing))
                {
                    totals[date] = existing + minutes;
                }
                else
                {
                    totals[date] = minutes;
                }
            }

            return totals;
        }

        private static double NormalizeMinutes(FocusSessionRecord record)
        {
            if (record.ActualMinutes > 0)
            {
                return record.ActualMinutes;
            }

            if (record.StartedAtLocal != DateTime.MinValue && record.EndedAtLocal != DateTime.MinValue)
            {
                var duration = record.EndedAtLocal - record.StartedAtLocal;
                if (duration.TotalMinutes > 0)
                {
                    return duration.TotalMinutes;
                }
            }

            return 0;
        }

        private static DateTime GetReferenceTime(FocusSessionRecord record)
        {
            if (record.StartedAtLocal != DateTime.MinValue)
            {
                return record.StartedAtLocal;
            }

            if (record.EndedAtLocal != DateTime.MinValue)
            {
                return record.EndedAtLocal;
            }

            return DateTime.MinValue;
        }

        private static DateTime GetWeekStart(DateTime date)
        {
            var diff = (7 + (date.DayOfWeek - DayOfWeek.Monday)) % 7;
            return date.AddDays(-diff).Date;
        }

        private static void Accumulate(Dictionary<string, double> map, string key, double value)
        {
            double existing;
            if (map.TryGetValue(key, out existing))
            {
                map[key] = existing + value;
            }
            else
            {
                map[key] = value;
            }
        }

        private static double GetMaxValue(Dictionary<string, double> map)
        {
            var max = 0.0;
            foreach (var value in map.Values)
            {
                if (value > max)
                {
                    max = value;
                }
            }

            return max;
        }
    }
}
