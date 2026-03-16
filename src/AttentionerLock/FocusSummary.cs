namespace AttentionerLock
{
    internal sealed class FocusSummary
    {
        public double TodayMinutes { get; set; }
        public double WeekMinutes { get; set; }
        public double MonthMinutes { get; set; }
        public double YearMinutes { get; set; }

        public double MaxSingleMinutes { get; set; }
        public double MaxDayMinutes { get; set; }
        public double MaxWeekMinutes { get; set; }
        public double MaxMonthMinutes { get; set; }
    }
}
