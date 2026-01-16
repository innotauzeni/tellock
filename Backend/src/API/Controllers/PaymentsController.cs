using Application.Interfaces;
using Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading.Tasks;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class PaymentsController : ControllerBase
    {
        private readonly IApplicationDbContext _context;
        private readonly ICommandService _commandService;

        public PaymentsController(IApplicationDbContext context, ICommandService commandService)
        {
            _context = context;
            _commandService = commandService;
        }

        /// <summary>
        /// Confirm payment received
        /// </summary>
        [HttpPost("confirm")]
        public async Task<IActionResult> ConfirmPayment([FromBody] ConfirmPaymentRequest request)
        {
            try
            {
                // Find payment plan
                var paymentPlan = await _context.PaymentPlans
                    .Include(p => p.Device)
                    .Include(p => p.Payments)
                    .FirstOrDefaultAsync(p => p.Id == request.PaymentPlanId);

                if (paymentPlan == null)
                {
                    return NotFound("Payment plan not found");
                }

                // Create payment record
                var payment = new Payment
                {
                    Id = Guid.NewGuid(),
                    PaymentPlanId = paymentPlan.Id,
                    Amount = request.Amount,
                    PaymentDate = DateTime.UtcNow,
                    DueDate = request.DueDate,
                    WeekNumber = request.WeekNumber,
                    Status = PaymentStatus.Paid,
                    TransactionReference = request.TransactionReference,
                    PaymentMethod = request.PaymentMethod,
                    ConfirmedAt = DateTime.UtcNow
                };

                _context.Payments.Add(payment);
                await _context.SaveChangesAsync();

                // Check if device should be unlocked
                var shouldBeLocked = await _commandService.ShouldDeviceBeLocked(paymentPlan);

                if (!shouldBeLocked && paymentPlan.Device.IsLocked)
                {
                    // Create unlock command
                    await _commandService.CreateUnlockCommand(paymentPlan.DeviceId);
                }

                // Check if payment plan is complete
                var totalPaid = await _context.Payments
                    .Where(p => p.PaymentPlanId == paymentPlan.Id && p.Status == PaymentStatus.Paid)
                    .SumAsync(p => p.Amount);

                if (totalPaid >= paymentPlan.TotalAmount)
                {
                    paymentPlan.Status = PaymentPlanStatus.Completed;
                    paymentPlan.CompletedDate = DateTime.UtcNow;
                    await _context.SaveChangesAsync();
                }

                return Ok(new
                {
                    success = true,
                    paymentId = payment.Id,
                    message = "Payment confirmed",
                    unlockTriggered = !shouldBeLocked && paymentPlan.Device.IsLocked
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Get payment history
        /// </summary>
        [HttpGet("plan/{paymentPlanId}")]
        public async Task<IActionResult> GetPaymentHistory(Guid paymentPlanId)
        {
            try
            {
                var payments = await _context.Payments
                    .Where(p => p.PaymentPlanId == paymentPlanId)
                    .OrderByDescending(p => p.PaymentDate)
                    .ToListAsync();

                return Ok(payments);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }
    }

    public class ConfirmPaymentRequest
    {
        public Guid PaymentPlanId { get; set; }
        public decimal Amount { get; set; }
        public DateTime DueDate { get; set; }
        public int WeekNumber { get; set; }
        public string TransactionReference { get; set; }
        public string PaymentMethod { get; set; }
    }
}
