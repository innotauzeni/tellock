using MediatR;
using System;

namespace Application.Commands
{
    public class CreatePaymentPlanCommand : IRequest<CreatePaymentPlanResponse>
    {
        public Guid CustomerId { get; set; }
        public Guid DeviceId { get; set; }
        public string PhoneModel { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal DepositAmount { get; set; }
        public int DurationWeeks { get; set; }
        public int GracePeriodHours { get; set; }
    }

    public class CreatePaymentPlanResponse
    {
        public Guid PaymentPlanId { get; set; }
        public bool Success { get; set; }
        public string Message { get; set; }
    }
}
