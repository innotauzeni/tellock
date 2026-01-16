using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Web.Models
{
    public class PhoneViewModel
    {
        public Guid Id { get; set; }
        public string IMEI { get; set; }
        public string AndroidId { get; set; }
        public string Model { get; set; }
        public string Manufacturer { get; set; }
        public string OsVersion { get; set; }
        public string Status { get; set; }
        public bool IsLocked { get; set; }
        public DateTime RegisteredAt { get; set; }
        public string CustomerName { get; set; }
        public bool HasCustomer { get; set; }
    }

    public class PhoneDetailsViewModel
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
        public PaymentPlanSummaryViewModel PaymentPlan { get; set; }
    }

    public class RegisterPhoneViewModel
    {
        [Required]
        [Display(Name = "IMEI")]
        public string IMEI { get; set; }

        [Display(Name = "Android ID")]
        public string AndroidId { get; set; }

        [Required]
        [Display(Name = "Model")]
        public string Model { get; set; }

        [Required]
        [Display(Name = "Manufacturer")]
        public string Manufacturer { get; set; }

        [Display(Name = "OS Version")]
        public string OsVersion { get; set; }
    }

    public class AssignCustomerViewModel
    {
        public Guid DeviceId { get; set; }
        public string DeviceModel { get; set; }

        [Required]
        [Display(Name = "Customer")]
        public Guid CustomerId { get; set; }

        public List<CustomerOption> Customers { get; set; } = new();
    }

    public class CustomerOption
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string PhoneNumber { get; set; }
    }

    public class PaymentPlanSummaryViewModel
    {
        public Guid Id { get; set; }
        public string PhoneModel { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal DepositAmount { get; set; }
        public decimal RemainingAmount { get; set; }
        public decimal WeeklyAmount { get; set; }
        public int DurationWeeks { get; set; }
        public int PaidWeeks { get; set; }
        public int OverdueWeeks { get; set; }
        public string Status { get; set; }
    }
}
