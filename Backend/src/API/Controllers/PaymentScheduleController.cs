using Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class PaymentScheduleController : ControllerBase
    {
        private readonly IApplicationDbContext _context;

        public PaymentScheduleController(IApplicationDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Get payment schedule for a device
        /// </summary>
        [HttpGet("device/{deviceId}")]
        public async Task<IActionResult> GetDeviceSchedule(Guid deviceId)
        {
            try
            {
                var device = await _context.Devices
                    .Include(d => d.ActivePaymentPlan)
                        .ThenInclude(p => p.Payments)
                    .Include(d => d.Customer)
                    .FirstOrDefaultAsync(d => d.Id == deviceId);

                if (device == null)
                {
                    return NotFound("Device not found");
                }

                if (device.ActivePaymentPlan == null)
                {
                    return NotFound("No active payment plan");
                }

                var plan = device.ActivePaymentPlan;
                var payments = plan.Payments.OrderBy(p => p.WeekNumber).ToList();

                // Calculate summary
                var totalPaid = payments.Where(p => p.Status == Domain.Entities.PaymentStatus.Paid)
                                       .Sum(p => p.Amount);
                var remainingAmount = plan.RemainingAmount - totalPaid;
                var paidWeeks = payments.Count(p => p.Status == Domain.Entities.PaymentStatus.Paid);
                var overduePayments = payments.Where(p => p.Status == Domain.Entities.PaymentStatus.Overdue).ToList();
                var nextDuePayment = payments.FirstOrDefault(p => p.Status == Domain.Entities.PaymentStatus.Pending);

                var response = new
                {
                    customer = new
                    {
                        name = $"{device.Customer.FirstName} {device.Customer.LastName}",
                        phone = device.Customer.PhoneNumber
                    },
                    plan = new
                    {
                        phoneModel = plan.PhoneModel,
                        totalAmount = plan.TotalAmount,
                        depositAmount = plan.DepositAmount,
                        remainingAmount = remainingAmount,
                        weeklyAmount = plan.WeeklyAmount,
                        durationWeeks = plan.DurationWeeks,
                        startDate = plan.StartDate,
                        expectedEndDate = plan.ExpectedEndDate,
                        status = plan.Status.ToString()
                    },
                    summary = new
                    {
                        totalPaid = totalPaid,
                        remainingBalance = remainingAmount,
                        paidWeeks = paidWeeks,
                        remainingWeeks = plan.DurationWeeks - paidWeeks,
                        progressPercentage = (int)((paidWeeks / (double)plan.DurationWeeks) * 100),
                        isOverdue = overduePayments.Any(),
                        overdueAmount = overduePayments.Sum(p => p.Amount)
                    },
                    nextPayment = nextDuePayment != null ? new
                    {
                        weekNumber = nextDuePayment.WeekNumber,
                        amount = nextDuePayment.Amount,
                        dueDate = nextDuePayment.DueDate,
                        daysUntilDue = (nextDuePayment.DueDate - DateTime.UtcNow).Days
                    } : null,
                    schedule = payments.Select(p => new
                    {
                        id = p.Id,
                        weekNumber = p.WeekNumber,
                        amount = p.Amount,
                        dueDate = p.DueDate,
                        paymentDate = p.PaymentDate,
                        status = p.Status.ToString(),
                        transactionReference = p.TransactionReference,
                        paymentMethod = p.PaymentMethod,
                        isPaid = p.Status == Domain.Entities.PaymentStatus.Paid,
                        isOverdue = p.Status == Domain.Entities.PaymentStatus.Overdue,
                        isPending = p.Status == Domain.Entities.PaymentStatus.Pending
                    }).ToList()
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }
    }
}
