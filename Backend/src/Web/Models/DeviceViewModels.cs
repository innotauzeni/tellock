using System;
using System.Collections.Generic;

namespace Web.Models
{
    public class DeviceListViewModel
    {
        public Guid Id { get; set; }
        public string IMEI { get; set; }
        public string Model { get; set; }
        public string CustomerName { get; set; }
        public string Status { get; set; }
        public bool IsLocked { get; set; }
        public DateTime? LastCheckIn { get; set; }
        public bool HasOverduePayments { get; set; }
        public int DaysOverdue { get; set; }
    }

    public class DeviceDetailsViewModel
    {
        public Guid Id { get; set; }
        public string IMEI { get; set; }
        public string AndroidId { get; set; }
        public string Model { get; set; }
        public string Manufacturer { get; set; }
        public string OsVersion { get; set; }
        public string AppVersion { get; set; }
        public string Status { get; set; }
        public bool IsLocked { get; set; }
        public DateTime RegisteredAt { get; set; }
        public DateTime? LastCheckIn { get; set; }
        public string CustomerName { get; set; }
        public Guid? CustomerId { get; set; }
        public PaymentPlanDetailsViewModel PaymentPlan { get; set; }
        public List<LockEventViewModel> LockHistory { get; set; } = new();
    }

    public class PaymentPlanDetailsViewModel
    {
        public Guid Id { get; set; }
        public string PhoneModel { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal DepositAmount { get; set; }
        public decimal RemainingAmount { get; set; }
        public decimal WeeklyAmount { get; set; }
        public int DurationWeeks { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string Status { get; set; }
        public List<PaymentItemViewModel> Payments { get; set; } = new();
    }

    public class PaymentItemViewModel
    {
        public Guid Id { get; set; }
        public int WeekNumber { get; set; }
        public decimal Amount { get; set; }
        public DateTime DueDate { get; set; }
        public DateTime? PaymentDate { get; set; }
        public string Status { get; set; }
        public string PaymentMethod { get; set; }
    }

    public class LockEventViewModel
    {
        public DateTime Timestamp { get; set; }
        public string EventType { get; set; }
        public string Reason { get; set; }
        public bool IsManual { get; set; }
        public string PerformedBy { get; set; }
    }
}
