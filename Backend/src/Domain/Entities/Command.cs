using System;

namespace Domain.Entities
{
    public class Command
    {
        public Guid Id { get; set; }
        public Guid DeviceId { get; set; }
        public Device Device { get; set; }
        public CommandType Type { get; set; }
        public string Payload { get; set; }
        public string Signature { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime ExpiresAt { get; set; }
        public CommandStatus Status { get; set; }
        public DateTime? ExecutedAt { get; set; }
        public bool Success { get; set; }
        public string ErrorMessage { get; set; }
    }

    public enum CommandType
    {
        Lock,
        Unlock,
        Update,
        Wipe
    }

    public enum CommandStatus
    {
        Pending,
        Delivered,
        Executed,
        Failed,
        Expired
    }
}
