using System;

namespace AttentionerLock
{
    internal static class TaskModeHelper
    {
        public const string Daily = "daily";
        public const string Monday = "monday";
        public const string Tuesday = "tuesday";
        public const string Wednesday = "wednesday";
        public const string Thursday = "thursday";
        public const string Friday = "friday";
        public const string Saturday = "saturday";
        public const string Sunday = "sunday";
        public const string TodayOnly = "today_only";

        public static string Normalize(string mode)
        {
            if (string.IsNullOrWhiteSpace(mode))
            {
                return Daily;
            }

            var text = mode.Trim();
            if (string.Equals(text, Daily, StringComparison.OrdinalIgnoreCase))
            {
                return Daily;
            }

            if (string.Equals(text, Monday, StringComparison.OrdinalIgnoreCase))
            {
                return Monday;
            }

            if (string.Equals(text, Tuesday, StringComparison.OrdinalIgnoreCase))
            {
                return Tuesday;
            }

            if (string.Equals(text, Wednesday, StringComparison.OrdinalIgnoreCase))
            {
                return Wednesday;
            }

            if (string.Equals(text, Thursday, StringComparison.OrdinalIgnoreCase))
            {
                return Thursday;
            }

            if (string.Equals(text, Friday, StringComparison.OrdinalIgnoreCase))
            {
                return Friday;
            }

            if (string.Equals(text, Saturday, StringComparison.OrdinalIgnoreCase))
            {
                return Saturday;
            }

            if (string.Equals(text, Sunday, StringComparison.OrdinalIgnoreCase))
            {
                return Sunday;
            }

            if (string.Equals(text, TodayOnly, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(text, "today", StringComparison.OrdinalIgnoreCase))
            {
                return TodayOnly;
            }

            return Daily;
        }

        public static bool IsDueOnDate(TaskDefinition task, DateTime date)
        {
            if (task == null)
            {
                return false;
            }

            return IsDueOnDate(task.Mode, task.TargetDateLocal, date);
        }

        public static bool IsDueOnDate(string mode, DateTime targetDateLocal, DateTime date)
        {
            var normalized = Normalize(mode);
            var safeDate = date.Date;
            if (string.Equals(normalized, Daily, StringComparison.Ordinal))
            {
                return true;
            }

            if (string.Equals(normalized, TodayOnly, StringComparison.Ordinal))
            {
                return targetDateLocal.Date == safeDate;
            }

            var weekday = safeDate.DayOfWeek;
            return (weekday == DayOfWeek.Monday && string.Equals(normalized, Monday, StringComparison.Ordinal)) ||
                   (weekday == DayOfWeek.Tuesday && string.Equals(normalized, Tuesday, StringComparison.Ordinal)) ||
                   (weekday == DayOfWeek.Wednesday && string.Equals(normalized, Wednesday, StringComparison.Ordinal)) ||
                   (weekday == DayOfWeek.Thursday && string.Equals(normalized, Thursday, StringComparison.Ordinal)) ||
                   (weekday == DayOfWeek.Friday && string.Equals(normalized, Friday, StringComparison.Ordinal)) ||
                   (weekday == DayOfWeek.Saturday && string.Equals(normalized, Saturday, StringComparison.Ordinal)) ||
                   (weekday == DayOfWeek.Sunday && string.Equals(normalized, Sunday, StringComparison.Ordinal));
        }

        public static string ToLocalizedText(string language, string mode)
        {
            var normalized = Normalize(mode);
            if (string.Equals(normalized, Daily, StringComparison.Ordinal))
            {
                return I18n.T(language, "task_mode_daily");
            }

            if (string.Equals(normalized, Monday, StringComparison.Ordinal))
            {
                return I18n.T(language, "task_mode_monday");
            }

            if (string.Equals(normalized, Tuesday, StringComparison.Ordinal))
            {
                return I18n.T(language, "task_mode_tuesday");
            }

            if (string.Equals(normalized, Wednesday, StringComparison.Ordinal))
            {
                return I18n.T(language, "task_mode_wednesday");
            }

            if (string.Equals(normalized, Thursday, StringComparison.Ordinal))
            {
                return I18n.T(language, "task_mode_thursday");
            }

            if (string.Equals(normalized, Friday, StringComparison.Ordinal))
            {
                return I18n.T(language, "task_mode_friday");
            }

            if (string.Equals(normalized, Saturday, StringComparison.Ordinal))
            {
                return I18n.T(language, "task_mode_saturday");
            }

            if (string.Equals(normalized, Sunday, StringComparison.Ordinal))
            {
                return I18n.T(language, "task_mode_sunday");
            }

            if (string.Equals(normalized, TodayOnly, StringComparison.Ordinal))
            {
                return I18n.T(language, "task_mode_today_only");
            }

            return normalized;
        }
    }
}
