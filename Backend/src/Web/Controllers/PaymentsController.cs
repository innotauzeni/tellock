using Application.Interfaces;
using Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using Web.Models;

namespace Web.Controllers
{
    [Authorize(Policy = "ViewPayments")]
    public class PaymentsController : Controller
    {
        private readonly IApplicationDbContext _context;
        private readonly ICommandService _commandService;

        public PaymentsController(IApplicationDbContext context, ICommandService commandService)
        {
            _context = context;
            _commandService = commandService;
        }

        // GET: Payments
        public async Task<IActionResult> Index(string search, string status)
        {
            var query = _context.Payments
                .Include(p => p.PaymentPlan)
                    .ThenInclude(pp => pp.Device)
                        .ThenInclude(d => d.Customer)
                .AsQueryable();

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(p =>
                    p.TransactionReference.Contains(search) ||
                    p.PaymentPlan.Device.Customer.FirstName.Contains(search) ||
                    p.PaymentPlan.Device.Customer.LastName.Contains(search));
            }

            if (!string.IsNullOrEmpty(status))
            {
                var statusEnum = Enum.Parse<PaymentStatus>(status);
                query = query.Where(p => p.Status == statusEnum);
            }

            var payments = await query
                .OrderByDescending(p => p.DueDate)
                .ToListAsync();

            var model = payments.Select(p => new PaymentViewModel
            {
                Id = p.Id,
                CustomerName = $"{p.PaymentPlan.Device.Customer.FirstName} {p.PaymentPlan.Device.Customer.LastName}",
                PhoneModel = p.PaymentPlan.PhoneModel,
                Amount = p.Amount,
                DueDate = p.DueDate,
                PaymentDate = p.PaymentDate,
                WeekNumber = p.WeekNumber,
                Status = p.Status.ToString(),
                PaymentMethod = p.PaymentMethod,
                TransactionReference = p.TransactionReference
            }).ToList();

            ViewBag.Search = search;
            ViewBag.Status = status;

            return View(model);
        }

        // GET: Payments/Details/5
        public async Task<IActionResult> Details(Guid id)
        {
            var payment = await _context.Payments
                .Include(p => p.PaymentPlan)
                    .ThenInclude(pp => pp.Device)
                        .ThenInclude(d => d.Customer)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (payment == null)
                return NotFound();

            var model = new PaymentDetailsViewModel
            {
                Id = payment.Id,
                PaymentPlanId = payment.PaymentPlanId,
                CustomerName = $"{payment.PaymentPlan.Device.Customer.FirstName} {payment.PaymentPlan.Device.Customer.LastName}",
                CustomerId = payment.PaymentPlan.Device.CustomerId.Value,
                PhoneModel = payment.PaymentPlan.PhoneModel,
                DeviceId = payment.PaymentPlan.DeviceId,
                Amount = payment.Amount,
                DueDate = payment.DueDate,
                PaymentDate = payment.PaymentDate,
                WeekNumber = payment.WeekNumber,
                Status = payment.Status.ToString(),
                PaymentMethod = payment.PaymentMethod,
                TransactionReference = payment.TransactionReference,
                ConfirmedAt = payment.ConfirmedAt
            };

            return View(model);
        }

        // GET: Payments/WalkIn
        [Authorize(Policy = "ManagePayments")]
        public async Task<IActionResult> WalkIn()
        {
            var customers = await _context.Customers
                .Where(c => c.Status == CustomerStatus.Active)
                .OrderBy(c => c.FirstName)
                .ToListAsync();

            var model = new RecordWalkInPaymentViewModel
            {
                Customers = customers.Select(c => new CustomerOption
                {
                    Id = c.Id,
                    Name = $"{c.FirstName} {c.LastName}",
                    PhoneNumber = c.PhoneNumber
                }).ToList()
            };

            return View(model);
        }

        // POST: Payments/WalkIn
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "ManagePayments")]
        public async Task<IActionResult> WalkIn(RecordWalkInPaymentViewModel model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var paymentPlan = await _context.PaymentPlans
                        .Include(pp => pp.Payments)
                        .Include(pp => pp.Device)
                        .FirstOrDefaultAsync(pp => pp.Id == model.PaymentPlanId);

                    if (paymentPlan == null)
                    {
                        ModelState.AddModelError("", "Payment plan not found");
                        return View(model);
                    }

                    // Find next pending payment
                    var nextPayment = paymentPlan.Payments
                        .Where(p => p.Status == PaymentStatus.Pending || p.Status == PaymentStatus.Overdue)
                        .OrderBy(p => p.WeekNumber)
                        .FirstOrDefault();

                    if (nextPayment == null)
                    {
                        ModelState.AddModelError("", "No pending payments found");
                        return View(model);
                    }

                    // Record payment
                    nextPayment.Status = PaymentStatus.Paid;
                    nextPayment.PaymentDate = DateTime.UtcNow;
                    nextPayment.PaymentMethod = model.PaymentMethod;
                    nextPayment.TransactionReference = model.TransactionReference ?? $"WALKIN-{DateTime.UtcNow:yyyyMMddHHmmss}";
                    nextPayment.ConfirmedAt = DateTime.UtcNow;

                    // Check if all payments are paid
                    var allPaid = paymentPlan.Payments.All(p => p.Status == PaymentStatus.Paid);
                    if (allPaid)
                    {
                        paymentPlan.Status = PaymentPlanStatus.Completed;
                    }

                    // Check if device should be unlocked
                    var hasOverdue = paymentPlan.Payments.Any(p => p.Status == PaymentStatus.Overdue);
                    if (!hasOverdue && paymentPlan.Device.IsLocked)
                    {
                        await _commandService.CreateUnlockCommand(paymentPlan.DeviceId);
                        paymentPlan.Device.IsLocked = false;
                        paymentPlan.Device.Status = DeviceStatus.Active;

                        // Create lock event
                        var lockEvent = new LockEvent
                        {
                            Id = Guid.NewGuid(),
                            DeviceId = paymentPlan.DeviceId,
                            EventType = LockEventType.Unlocked,
                            Timestamp = DateTime.UtcNow,
                            Reason = "Payment received - walk-in",
                            IsManual = true,
                            PerformedBy = User.Identity.Name
                        };
                        _context.LockEvents.Add(lockEvent);
                    }

                    await _context.SaveChangesAsync();

                    TempData["Success"] = "Payment recorded successfully";
                    return RedirectToAction(nameof(Details), new { id = nextPayment.Id });
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Error recording payment: {ex.Message}");
                }
            }

            // Reload data
            var customers = await _context.Customers
                .Where(c => c.Status == CustomerStatus.Active)
                .OrderBy(c => c.FirstName)
                .ToListAsync();

            model.Customers = customers.Select(c => new CustomerOption
            {
                Id = c.Id,
                Name = $"{c.FirstName} {c.LastName}",
                PhoneNumber = c.PhoneNumber
            }).ToList();

            return View(model);
        }

        // GET: Payments/GetDevices?customerId=xxx
        [HttpGet]
        public async Task<IActionResult> GetDevices(Guid customerId)
        {
            var devices = await _context.Devices
                .Where(d => d.CustomerId == customerId && d.ActivePaymentPlanId != null)
                .Select(d => new
                {
                    id = d.Id,
                    model = d.Model,
                    imei = d.IMEI
                })
                .ToListAsync();

            return Json(devices);
        }

        // GET: Payments/GetPaymentPlans?deviceId=xxx
        [HttpGet]
        public async Task<IActionResult> GetPaymentPlans(Guid deviceId)
        {
            var paymentPlans = await _context.PaymentPlans
                .Where(pp => pp.DeviceId == deviceId && pp.Status == PaymentPlanStatus.Active)
                .Select(pp => new
                {
                    id = pp.Id,
                    phoneModel = pp.PhoneModel,
                    remainingAmount = pp.RemainingAmount,
                    status = pp.Status.ToString()
                })
                .ToListAsync();

            return Json(paymentPlans);
        }

        // GET: Payments/Confirm/5
        [Authorize(Policy = "ManagePayments")]
        public async Task<IActionResult> Confirm(Guid id)
        {
            var payment = await _context.Payments
                .Include(p => p.PaymentPlan)
                    .ThenInclude(pp => pp.Device)
                        .ThenInclude(d => d.Customer)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (payment == null)
                return NotFound();

            if (payment.Status == PaymentStatus.Paid)
            {
                TempData["Warning"] = "Payment already confirmed";
                return RedirectToAction(nameof(Details), new { id });
            }

            var model = new ConfirmPaymentViewModel
            {
                PaymentId = payment.Id,
                CustomerName = $"{payment.PaymentPlan.Device.Customer.FirstName} {payment.PaymentPlan.Device.Customer.LastName}",
                PhoneModel = payment.PaymentPlan.PhoneModel,
                Amount = payment.Amount,
                WeekNumber = payment.WeekNumber,
                DueDate = payment.DueDate,
                TransactionReference = payment.TransactionReference
            };

            return View(model);
        }

        // POST: Payments/Confirm
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "ManagePayments")]
        public async Task<IActionResult> Confirm(ConfirmPaymentViewModel model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var payment = await _context.Payments
                        .Include(p => p.PaymentPlan)
                            .ThenInclude(pp => pp.Device)
                        .Include(p => p.PaymentPlan)
                            .ThenInclude(pp => pp.Payments)
                        .FirstOrDefaultAsync(p => p.Id == model.PaymentId);

                    if (payment == null)
                        return NotFound();

                    payment.Status = PaymentStatus.Paid;
                    payment.PaymentDate = DateTime.UtcNow;
                    payment.PaymentMethod = model.PaymentMethod;
                    payment.ConfirmedAt = DateTime.UtcNow;

                    // Check if all payments are paid
                    var allPaid = payment.PaymentPlan.Payments.All(p => p.Status == PaymentStatus.Paid);
                    if (allPaid)
                    {
                        payment.PaymentPlan.Status = PaymentPlanStatus.Completed;
                    }

                    // Check if device should be unlocked
                    var hasOverdue = payment.PaymentPlan.Payments.Any(p => p.Status == PaymentStatus.Overdue);
                    if (!hasOverdue && payment.PaymentPlan.Device.IsLocked)
                    {
                        await _commandService.CreateUnlockCommand(payment.PaymentPlan.DeviceId);
                        payment.PaymentPlan.Device.IsLocked = false;
                        payment.PaymentPlan.Device.Status = DeviceStatus.Active;

                        // Create lock event
                        var lockEvent = new LockEvent
                        {
                            Id = Guid.NewGuid(),
                            DeviceId = payment.PaymentPlan.DeviceId,
                            EventType = LockEventType.Unlocked,
                            Timestamp = DateTime.UtcNow,
                            Reason = "Payment confirmed",
                            IsManual = true,
                            PerformedBy = User.Identity.Name
                        };
                        _context.LockEvents.Add(lockEvent);
                    }

                    await _context.SaveChangesAsync();

                    TempData["Success"] = "Payment confirmed successfully";
                    return RedirectToAction(nameof(Details), new { id = payment.Id });
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Error confirming payment: {ex.Message}");
                }
            }

            return View(model);
        }
    }
}
