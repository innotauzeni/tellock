using Application.Interfaces;
using Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Backend.Pages.Admin
{
    public class PaymentsModel : PageModel
    {
        private readonly IApplicationDbContext _context;
        private readonly ICommandService _commandService;

        public PaymentsModel(IApplicationDbContext context, ICommandService commandService)
        {
            _context = context;
            _commandService = commandService;
        }

        public List<PaymentDto> PendingPayments { get; set; }

        public async Task OnGetAsync()
        {
            var payments = await _context.Payments
                .Include(p => p.PaymentPlan)
                    .ThenInclude(pp => pp.Customer)
                .Include(p => p.PaymentPlan)
                    .ThenInclude(pp => pp.Device)
                .Where(p => p.Status == PaymentStatus.Pending || p.Status == PaymentStatus.Overdue)
                .OrderBy(p => p.DueDate)
                .ToListAsync();

            PendingPayments = payments.Select(p => new PaymentDto
            {
                Id = p.Id,
                CustomerName = $"{p.PaymentPlan.Customer.FirstName} {p.PaymentPlan.Customer.LastName}",
                PhoneModel = p.PaymentPlan.PhoneModel,
                WeekNumber = p.WeekNumber,
                Amount = p.Amount,
                DueDate = p.DueDate,
                Status = p.Status.ToString()
            }).ToList();
        }

        public async Task<IActionResult> OnPostConfirmPaymentAsync(Guid paymentId, string transactionRef, string paymentMethod)
        {
            try
            {
                var payment = await _context.Payments
                    .Include(p => p.PaymentPlan)
                        .ThenInclude(pp => pp.Device)
                    .FirstOrDefaultAsync(p => p.Id == paymentId);

                if (payment == null)
                {
                    TempData["Error"] = "Payment not found";
                    return RedirectToPage();
                }

                // Update payment
                payment.Status = PaymentStatus.Paid;
                payment.PaymentDate = DateTime.UtcNow;
                payment.ConfirmedAt = DateTime.UtcNow;
                payment.TransactionReference = transactionRef;
                payment.PaymentMethod = paymentMethod;

                await _context.SaveChangesAsync();

                // Check if device should be unlocked
                var shouldBeLocked = await _commandService.ShouldDeviceBeLocked(payment.PaymentPlan);

                if (!shouldBeLocked && payment.PaymentPlan.Device.IsLocked)
                {
                    // Create unlock command
                    await _commandService.CreateUnlockCommand(payment.PaymentPlan.DeviceId);
                    
                    payment.PaymentPlan.Device.IsLocked = false;
                    await _context.SaveChangesAsync();
                }

                // Check if payment plan is complete
                var allPayments = await _context.Payments
                    .Where(p => p.PaymentPlanId == payment.PaymentPlanId)
                    .ToListAsync();

                var totalPaid = allPayments.Where(p => p.Status == PaymentStatus.Paid).Sum(p => p.Amount);

                if (totalPaid >= payment.PaymentPlan.RemainingAmount)
                {
                    payment.PaymentPlan.Status = PaymentPlanStatus.Completed;
                    payment.PaymentPlan.CompletedDate = DateTime.UtcNow;
                    await _context.SaveChangesAsync();
                }

                TempData["Success"] = $"Payment confirmed successfully! {(shouldBeLocked ? "" : "Device unlocked.")}";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error confirming payment: {ex.Message}";
            }

            return RedirectToPage();
        }
    }

    public class PaymentDto
    {
        public Guid Id { get; set; }
        public string CustomerName { get; set; }
        public string PhoneModel { get; set; }
        public int WeekNumber { get; set; }
        public decimal Amount { get; set; }
        public DateTime DueDate { get; set; }
        public string Status { get; set; }
    }
}
