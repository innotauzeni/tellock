using System;

namespace Domain.Entities
{
    public class Payment
    {
        public Guid Id { get; set; }
        public Guid PaymentPlanId { get; set; }
        public PaymentPlan PaymentPlan { get; set; }
        public decimal Amount { get; set; }
        public DateTime PaymentDate { get; set; }
        public DateTime DueDate { get; set; }
        public int WeekNumber { get; set; }
        public PaymentStatus Status { get; set; }
        public string TransactionReference { get; set; }
        public string PaymentMethod { get; set; }
        public DateTime? ConfirmedAt { get; set; }
    }

    public enum PaymentStatus
    {
        Pending,
        Paid,
        Overdue,
        Cancelled
    }
}
