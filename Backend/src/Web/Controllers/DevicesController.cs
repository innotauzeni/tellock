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
    [Authorize(Policy = "ViewDevices")]
    public class DevicesController : Controller
    {
        private readonly IApplicationDbContext _context;
        private readonly ICommandService _commandService;

        public DevicesController(IApplicationDbContext context, ICommandService commandService)
        {
            _context = context;
            _commandService = commandService;
        }

        // GET: Devices
        public async Task<IActionResult> Index(string search, string status, bool? locked)
        {
            var query = _context.Devices
                .Include(d => d.Customer)
                .Include(d => d.ActivePaymentPlan)
                    .ThenInclude(p => p.Payments)
                .AsQueryable();

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(d =>
                    d.Model.Contains(search) ||
                    d.IMEI.Contains(search) ||
                    d.Customer.FirstName.Contains(search) ||
                    d.Customer.LastName.Contains(search));
            }

            if (!string.IsNullOrEmpty(status))
            {
                var statusEnum = Enum.Parse<DeviceStatus>(status);
                query = query.Where(d => d.Status == statusEnum);
            }

            if (locked.HasValue)
            {
                query = query.Where(d => d.IsLocked == locked.Value);
            }

            var devices = await query
                .OrderByDescending(d => d.LastCheckIn)
                .ToListAsync();

            var model = devices.Select(d => new DeviceListViewModel
            {
                Id = d.Id,
                IMEI = d.IMEI,
                Model = d.Model,
                CustomerName = d.Customer != null ? $"{d.Customer.FirstName} {d.Customer.LastName}" : "Unassigned",
                Status = d.Status.ToString(),
                IsLocked = d.IsLocked,
                LastCheckIn = d.LastCheckIn,
                HasOverduePayments = d.ActivePaymentPlan?.Payments.Any(p => p.Status == PaymentStatus.Overdue) ?? false,
                DaysOverdue = d.ActivePaymentPlan?.Payments
                    .Where(p => p.Status == PaymentStatus.Overdue)
                    .Select(p => (DateTime.UtcNow - p.DueDate).Days)
                    .DefaultIfEmpty(0)
                    .Max() ?? 0
            }).ToList();

            ViewBag.Search = search;
            ViewBag.Status = status;
            ViewBag.Locked = locked;

            return View(model);
        }

        // GET: Devices/Details/5
        public async Task<IActionResult> Details(Guid id)
        {
            var device = await _context.Devices
                .Include(d => d.Customer)
                .Include(d => d.ActivePaymentPlan)
                    .ThenInclude(p => p.Payments)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (device == null)
                return NotFound();

            var model = new DeviceDetailsViewModel
            {
                Id = device.Id,
                IMEI = device.IMEI,
                AndroidId = device.AndroidId,
                Model = device.Model,
                Manufacturer = device.Manufacturer,
                OsVersion = device.OsVersion,
                AppVersion = device.AppVersion,
                Status = device.Status.ToString(),
                IsLocked = device.IsLocked,
                RegisteredAt = device.RegisteredAt,
                LastCheckIn = device.LastCheckIn,
                CustomerName = device.Customer != null ? $"{device.Customer.FirstName} {device.Customer.LastName}" : null,
                CustomerId = device.CustomerId
            };

            if (device.ActivePaymentPlan != null)
            {
                model.PaymentPlan = new PaymentPlanDetailsViewModel
                {
                    Id = device.ActivePaymentPlan.Id,
                    PhoneModel = device.ActivePaymentPlan.PhoneModel,
                    TotalAmount = device.ActivePaymentPlan.TotalAmount,
                    DepositAmount = device.ActivePaymentPlan.DepositAmount,
                    RemainingAmount = device.ActivePaymentPlan.RemainingAmount,
                    WeeklyAmount = device.ActivePaymentPlan.WeeklyAmount,
                    DurationWeeks = device.ActivePaymentPlan.DurationWeeks,
                    StartDate = device.ActivePaymentPlan.StartDate,
                    EndDate = device.ActivePaymentPlan.EndDate,
                    Status = device.ActivePaymentPlan.Status.ToString(),
                    Payments = device.ActivePaymentPlan.Payments
                        .OrderBy(p => p.WeekNumber)
                        .Select(p => new PaymentItemViewModel
                        {
                            Id = p.Id,
                            WeekNumber = p.WeekNumber,
                            Amount = p.Amount,
                            DueDate = p.DueDate,
                            PaymentDate = p.PaymentDate,
                            Status = p.Status.ToString(),
                            PaymentMethod = p.PaymentMethod
                        }).ToList()
                };
            }

            // Get lock history
            var lockEvents = await _context.LockEvents
                .Where(e => e.DeviceId == id)
                .OrderByDescending(e => e.Timestamp)
                .Take(20)
                .ToListAsync();

            model.LockHistory = lockEvents.Select(e => new LockEventViewModel
            {
                Timestamp = e.Timestamp,
                EventType = e.EventType.ToString(),
                Reason = e.Reason,
                IsManual = e.IsManual,
                PerformedBy = e.PerformedBy
            }).ToList();

            return View(model);
        }

        // POST: Devices/Lock/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "ManageDevices")]
        public async Task<IActionResult> Lock(Guid id, string reason)
        {
            try
            {
                var device = await _context.Devices.FindAsync(id);
                if (device == null)
                    return NotFound();

                if (device.IsLocked)
                {
                    TempData["Warning"] = "Device is already locked";
                    return RedirectToAction(nameof(Details), new { id });
                }

                // Create lock command
                await _commandService.CreateLockCommand(id, reason ?? "Manual lock by admin");

                // Update device status
                device.IsLocked = true;
                device.Status = DeviceStatus.Locked;

                // Create lock event
                var lockEvent = new LockEvent
                {
                    Id = Guid.NewGuid(),
                    DeviceId = id,
                    EventType = LockEventType.Locked,
                    Timestamp = DateTime.UtcNow,
                    Reason = reason ?? "Manual lock by admin",
                    IsManual = true,
                    PerformedBy = User.Identity.Name
                };

                _context.LockEvents.Add(lockEvent);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Device locked successfully";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Failed to lock device: {ex.Message}";
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: Devices/Unlock/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "ManageDevices")]
        public async Task<IActionResult> Unlock(Guid id)
        {
            try
            {
                var device = await _context.Devices.FindAsync(id);
                if (device == null)
                    return NotFound();

                if (!device.IsLocked)
                {
                    TempData["Warning"] = "Device is already unlocked";
                    return RedirectToAction(nameof(Details), new { id });
                }

                // Create unlock command
                await _commandService.CreateUnlockCommand(id);

                // Update device status
                device.IsLocked = false;
                device.Status = DeviceStatus.Active;

                // Create lock event
                var lockEvent = new LockEvent
                {
                    Id = Guid.NewGuid(),
                    DeviceId = id,
                    EventType = LockEventType.Unlocked,
                    Timestamp = DateTime.UtcNow,
                    Reason = "Manual unlock by admin",
                    IsManual = true,
                    PerformedBy = User.Identity.Name
                };

                _context.LockEvents.Add(lockEvent);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Device unlocked successfully";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Failed to unlock device: {ex.Message}";
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: Devices/Deactivate/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> Deactivate(Guid id)
        {
            var device = await _context.Devices
                .Include(d => d.ActivePaymentPlan)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (device == null)
                return NotFound();

            if (device.ActivePaymentPlan != null && device.ActivePaymentPlan.Status == PaymentPlanStatus.Active)
            {
                TempData["Error"] = "Cannot deactivate device with active payment plan";
                return RedirectToAction(nameof(Details), new { id });
            }

            device.Status = DeviceStatus.Deactivated;
            await _context.SaveChangesAsync();

            TempData["Success"] = "Device deactivated successfully";
            return RedirectToAction(nameof(Index));
        }
    }
}
