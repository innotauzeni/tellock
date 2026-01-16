using System;
using System.Collections.Generic;

namespace Domain.Entities
{
    public class Customer
    {
        public Guid Id { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string PhoneNumber { get; set; }
        public string Email { get; set; }
        public string NationalId { get; set; }
        public DateTime CreatedAt { get; set; }
        public CustomerStatus Status { get; set; }
        public ICollection<Device> Devices { get; set; }
        public ICollection<PaymentPlan> PaymentPlans { get; set; }
    }

    public enum CustomerStatus
    {
        Active,
        Suspended,
        Blacklisted
    }
}
