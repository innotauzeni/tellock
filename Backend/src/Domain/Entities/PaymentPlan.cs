using System;
using System.Collections.Generic;

namespace Domain.Entities
{
    public class PaymentPlan
    {
        public Guid Id { get; set; }
        public Guid CustomerId { get; set; }
        public Customer Customer { get; set; }
        public Guid DeviceId { get; set; }
        public Device Device { get; set; }
        public string PhoneModel { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal DepositAmount { get; set; }
        public decimal RemainingAmount { get; set; }
        public decimal WeeklyAmount { get; set; }
        public int DurationWeeks { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime ExpectedEndDate { get; set; }
        public DateTime? CompletedDate { get; set; }
        public PaymentPlanStatus Status { get; set; }
        public int GracePeriodHours { get; set; }
        public ICollection<Payment> Payments { get; set; }
    }

    public enum PaymentPlanStatus
    {
        Active,
        Completed,
        Defaulted,
        Cancelled
    }
}
