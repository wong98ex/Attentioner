using System;

namespace AttentionerLock
{
    internal sealed class TaskDailyRecord
    {
        public string TaskId { get; set; }
        public DateTime DateLocal { get; set; }
        public bool Completed { get; set; }
        public DateTime UpdatedAtLocal { get; set; }
    }
}
