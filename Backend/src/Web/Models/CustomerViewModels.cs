using Domain.Entities;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Web.Models
{
    public class CustomerViewModel
    {
        public Guid Id { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string PhoneNumber { get; set; }
        public string Email { get; set; }
        public string NationalId { get; set; }
        public string Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public int DeviceCount { get; set; }
        public string FullName => $"{FirstName} {LastName}";
    }

    public class CustomerDetailsViewModel
    {
        public Guid Id { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string PhoneNumber { get; set; }
        public string Email { get; set; }
        public string NationalId { get; set; }
        public string Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<DeviceViewModel> Devices { get; set; } = new();
        public string FullName => $"{FirstName} {LastName}";
    }

    public class CreateCustomerViewModel
    {
        [Required]
        [Display(Name = "First Name")]
        public string FirstName { get; set; }

        [Required]
        [Display(Name = "Last Name")]
        public string LastName { get; set; }

        [Required]
        [Phone]
        [Display(Name = "Phone Number")]
        public string PhoneNumber { get; set; }

        [EmailAddress]
        [Display(Name = "Email")]
        public string Email { get; set; }

        [Display(Name = "National ID")]
        public string NationalId { get; set; }
    }

    public class EditCustomerViewModel
    {
        public Guid Id { get; set; }

        [Required]
        [Display(Name = "First Name")]
        public string FirstName { get; set; }

        [Required]
        [Display(Name = "Last Name")]
        public string LastName { get; set; }

        [Required]
        [Phone]
        [Display(Name = "Phone Number")]
        public string PhoneNumber { get; set; }

        [EmailAddress]
        [Display(Name = "Email")]
        public string Email { get; set; }

        [Display(Name = "National ID")]
        public string NationalId { get; set; }

        [Required]
        public CustomerStatus Status { get; set; }
    }

    public class CreatePaymentPlanViewModel
    {
        public Guid CustomerId { get; set; }
        public string CustomerName { get; set; }

        [Required]
        [Display(Name = "Device")]
        public Guid DeviceId { get; set; }

        [Required]
        [Display(Name = "Phone Model")]
        public string PhoneModel { get; set; }

        [Required]
        [Range(0.01, 100000)]
        [Display(Name = "Total Amount")]
        public decimal TotalAmount { get; set; }

        [Required]
        [Range(0.01, 100000)]
        [Display(Name = "Deposit Amount")]
        public decimal DepositAmount { get; set; }

        [Required]
        [Range(1, 52)]
        [Display(Name = "Duration (Weeks)")]
        public int DurationWeeks { get; set; } = 9;

        [Required]
        [Range(0, 168)]
        [Display(Name = "Grace Period (Hours)")]
        public int GracePeriodHours { get; set; } = 48;

        public List<DeviceOption> AvailableDevices { get; set; } = new();
    }

    public class DeviceOption
    {
        public Guid Id { get; set; }
        public string IMEI { get; set; }
        public string Model { get; set; }
    }

    public class DeviceViewModel
    {
        public Guid Id { get; set; }
        public string IMEI { get; set; }
        public string Model { get; set; }
        public string Status { get; set; }
        public bool IsLocked { get; set; }
        public bool HasActivePaymentPlan { get; set; }
        public string PaymentPlanStatus { get; set; }
    }
}
