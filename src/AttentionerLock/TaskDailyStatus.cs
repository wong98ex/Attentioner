using System;

namespace AttentionerLock
{
    internal sealed class TaskDailyStatus
    {
        public string TaskId { get; set; }
        public string Title { get; set; }
        public string Mode { get; set; }
        public DateTime DateLocal { get; set; }
        public bool Completed { get; set; }
    }
}
