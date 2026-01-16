using System;

namespace Domain.Entities
{
    public class LockEvent
    {
        public Guid Id { get; set; }
        public Guid DeviceId { get; set; }
        public Device Device { get; set; }
        public LockEventType EventType { get; set; }
        public string Reason { get; set; }
        public DateTime Timestamp { get; set; }
        public Guid? InitiatedBy { get; set; }
        public bool IsManual { get; set; }
        public Guid? RelatedCommandId { get; set; }
    }

    public enum LockEventType
    {
        Locked,
        Unlocked,
        LockAttempted,
        UnlockAttempted
    }
}
