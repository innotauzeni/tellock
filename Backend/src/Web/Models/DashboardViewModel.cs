using System;
using System.Collections.Generic;

namespace Web.Models
{
    public class DashboardViewModel
    {
        public int TotalDevices { get; set; }
        public int ActiveDevices { get; set; }
        public int LockedDevices { get; set; }
        public int TotalCustomers { get; set; }
        public int ActiveCustomers { get; set; }
        public int TotalPaymentPlans { get; set; }
        public int ActivePaymentPlans { get; set; }
        public int CompletedPaymentPlans { get; set; }
        public int OverduePayments { get; set; }
        public decimal OverdueAmount { get; set; }
        public int PendingPayments { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal ThisMonthRevenue { get; set; }
        public List<OverdueDeviceViewModel> OverdueDevices { get; set; } = new();
        public List<ActivityViewModel> RecentActivity { get; set; } = new();
    }

    public class OverdueDeviceViewModel
    {
        public Guid DeviceId { get; set; }
        public string CustomerName { get; set; }
        public string PhoneModel { get; set; }
        public decimal OverdueAmount { get; set; }
        public int DaysOverdue { get; set; }
        public bool IsLocked { get; set; }
    }

    public class ActivityViewModel
    {
        public DateTime Timestamp { get; set; }
        public string DeviceModel { get; set; }
        public string EventType { get; set; }
        public string Reason { get; set; }
        public bool IsManual { get; set; }
    }
}
