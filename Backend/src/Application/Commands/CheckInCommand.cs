using MediatR;
using System;

namespace Application.Commands
{
    public class CheckInCommand : IRequest<CheckInResponse>
    {
        public Guid DeviceId { get; set; }
        public long Timestamp { get; set; }
        public bool IsLocked { get; set; }
        public string AppVersion { get; set; }
    }

    public class CheckInResponse
    {
        public string CommandId { get; set; }
        public string CommandType { get; set; } // LOCK, UNLOCK, UPDATE, NONE
        public string Reason { get; set; }
        public string PaymentDueDate { get; set; }
        public long Timestamp { get; set; }
        public string Signature { get; set; }
    }
}
