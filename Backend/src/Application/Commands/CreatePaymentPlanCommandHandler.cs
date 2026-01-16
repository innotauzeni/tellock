using Application.Interfaces;
using Domain.Entities;
using MediatR;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Commands
{
    public class CreatePaymentPlanCommandHandler : IRequestHandler<CreatePaymentPlanCommand, CreatePaymentPlanResponse>
    {
        private readonly IApplicationDbContext _context;

        public CreatePaymentPlanCommandHandler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<CreatePaymentPlanResponse> Handle(CreatePaymentPlanCommand request, CancellationToken cancellationToken)
        {
            try
            {
                // Calculate remaining amount
                var remainingAmount = request.TotalAmount - request.DepositAmount;
                var weeklyAmount = Math.Round(remainingAmount / request.DurationWeeks, 2);

                // Create payment plan
                var paymentPlan = new PaymentPlan
                {
                    Id = Guid.NewGuid(),
                    CustomerId = request.CustomerId,
                    DeviceId = request.DeviceId,
                    PhoneModel = request.PhoneModel,
                    TotalAmount = request.TotalAmount,
                    DepositAmount = request.DepositAmount,
                    RemainingAmount = remainingAmount,
                    WeeklyAmount = weeklyAmount,
                    DurationWeeks = request.DurationWeeks,
                    StartDate = DateTime.UtcNow,
                    ExpectedEndDate = DateTime.UtcNow.AddDays(request.DurationWeeks * 7),
                    Status = PaymentPlanStatus.Active,
                    GracePeriodHours = request.GracePeriodHours,
                    Payments = new List<Payment>()
                };

                // Generate payment schedule
                for (int week = 1; week <= request.DurationWeeks; week++)
                {
                    var payment = new Payment
                    {
                        Id = Guid.NewGuid(),
                        PaymentPlanId = paymentPlan.Id,
                        Amount = weeklyAmount,
                        DueDate = paymentPlan.StartDate.AddDays(week * 7),
                        WeekNumber = week,
                        Status = PaymentStatus.Pending
                    };
                    paymentPlan.Payments.Add(payment);
                }

                _context.PaymentPlans.Add(paymentPlan);

                // Update device
                var device = await _context.Devices.FindAsync(request.DeviceId);
                if (device != null)
                {
                    device.ActivePaymentPlanId = paymentPlan.Id;
                    device.Status = DeviceStatus.Active;
                }

                await _context.SaveChangesAsync(cancellationToken);

                return new CreatePaymentPlanResponse
                {
                    PaymentPlanId = paymentPlan.Id,
                    Success = true,
                    Message = "Payment plan created successfully"
                };
            }
            catch (Exception ex)
            {
                return new CreatePaymentPlanResponse
                {
                    Success = false,
                    Message = ex.Message
                };
            }
        }
    }
}
