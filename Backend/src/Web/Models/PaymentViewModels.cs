using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Web.Models
{
    public class PaymentViewModel
    {
        public Guid Id { get; set; }
        public string CustomerName { get; set; }
        public string PhoneModel { get; set; }
        public decimal Amount { get; set; }
        public DateTime DueDate { get; set; }
        public DateTime? PaymentDate { get; set; }
        public int WeekNumber { get; set; }
        public string Status { get; set; }
        public string PaymentMethod { get; set; }
        public string TransactionReference { get; set; }
    }

    public class PaymentDetailsViewModel
    {
        public Guid Id { get; set; }
        public Guid PaymentPlanId { get; set; }
        public string CustomerName { get; set; }
        public Guid CustomerId { get; set; }
        public string PhoneModel { get; set; }
        public Guid DeviceId { get; set; }
        public decimal Amount { get; set; }
        public DateTime DueDate { get; set; }
        public DateTime? PaymentDate { get; set; }
        public int WeekNumber { get; set; }
        public string Status { get; set; }
        public string PaymentMethod { get; set; }
        public string TransactionReference { get; set; }
        public DateTime? ConfirmedAt { get; set; }
    }

    public class RecordWalkInPaymentViewModel
    {
        [Required]
        [Display(Name = "Customer")]
        public Guid CustomerId { get; set; }

        [Required]
        [Display(Name = "Device")]
        public Guid DeviceId { get; set; }

        [Required]
        [Display(Name = "Payment Plan")]
        public Guid PaymentPlanId { get; set; }

        [Required]
        [Range(0.01, 100000)]
        [Display(Name = "Amount")]
        public decimal Amount { get; set; }

        [Required]
        [Display(Name = "Payment Method")]
        public string PaymentMethod { get; set; }

        [Display(Name = "Transaction Reference")]
        public string TransactionReference { get; set; }

        [Display(Name = "Notes")]
        public string Notes { get; set; }

        public List<CustomerOption> Customers { get; set; } = new();
        public List<DeviceOption> Devices { get; set; } = new();
        public List<PaymentPlanOption> PaymentPlans { get; set; } = new();
    }

    public class ConfirmPaymentViewModel
    {
        public Guid PaymentId { get; set; }
        public string CustomerName { get; set; }
        public string PhoneModel { get; set; }
        public decimal Amount { get; set; }
        public int WeekNumber { get; set; }
        public DateTime DueDate { get; set; }
        public string TransactionReference { get; set; }

        [Required]
        [Display(Name = "Payment Method")]
        public string PaymentMethod { get; set; }

        [Display(Name = "Notes")]
        public string Notes { get; set; }
    }

    public class PaymentPlanOption
    {
        public Guid Id { get; set; }
        public string PhoneModel { get; set; }
        public decimal RemainingAmount { get; set; }
        public string Status { get; set; }
    }
}
