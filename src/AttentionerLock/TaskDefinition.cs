using System;

namespace AttentionerLock
{
    internal sealed class TaskDefinition
    {
        public string TaskId { get; set; }
        public string Title { get; set; }
        public string Mode { get; set; }
        public DateTime CreatedAtLocal { get; set; }
        public DateTime TargetDateLocal { get; set; }
    }
}
