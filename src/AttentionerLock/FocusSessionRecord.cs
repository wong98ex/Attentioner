using System;

namespace AttentionerLock
{
    internal sealed class FocusSessionRecord
    {
        public string SessionId { get; set; }
        public DateTime StartedAtLocal { get; set; }
        public DateTime EndedAtLocal { get; set; }
        public int PlannedMinutes { get; set; }
        public double ActualMinutes { get; set; }
        public string EndType { get; set; }
        public string EarlyEndReason { get; set; }
        public string WallpaperPath { get; set; }
        public string Language { get; set; }
    }
}
