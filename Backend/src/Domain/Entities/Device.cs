using System;

namespace Domain.Entities
{
    public class Device
    {
        public Guid Id { get; set; }
        public string IMEI { get; set; }
        public string AndroidId { get; set; }
        public string Model { get; set; }
        public string Manufacturer { get; set; }
        public string OsVersion { get; set; }
        public string AppVersion { get; set; }
        public DeviceStatus Status { get; set; }
        public DateTime RegisteredAt { get; set; }
        public DateTime? LastCheckIn { get; set; }
        public bool IsLocked { get; set; }
        public Guid? CustomerId { get; set; }
        public Customer Customer { get; set; }
        public Guid? ActivePaymentPlanId { get; set; }
        public PaymentPlan ActivePaymentPlan { get; set; }
    }

    public enum DeviceStatus
    {
        Registered,
        Active,
        Locked,
        Unlocked,
        Suspended,
        Deactivated
    }
}
