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
    [Authorize]
    public class HomeController : Controller
    {
        private readonly IApplicationDbContext _context;
        private readonly ICommandService _commandService;

        public HomeController(IApplicationDbContext context, ICommandService commandService)
        {
            _context = context;
            _commandService = commandService;
        }

        public async Task<IActionResult> Index()
        {
            var model = new DashboardViewModel
            {
                TotalDevices = await _context.Devices.CountAsync(),
                ActiveDevices = await _context.Devices.CountAsync(d => d.Status == DeviceStatus.Active),
                LockedDevices = await _context.Devices.CountAsync(d => d.IsLocked),
                TotalCustomers = await _context.Customers.CountAsync(),
                ActiveCustomers = await _context.Customers.CountAsync(c => c.Status == CustomerStatus.Active),
                TotalPaymentPlans = await _context.PaymentPlans.CountAsync(),
                ActivePaymentPlans = await _context.PaymentPlans.CountAsync(p => p.Status == PaymentPlanStatus.Active),
                CompletedPaymentPlans = await _context.PaymentPlans.CountAsync(p => p.Status == PaymentPlanStatus.Completed)
            };

            // Overdue payments
            var overduePayments = await _context.Payments
                .Where(p => p.Status == PaymentStatus.Overdue)
                .ToListAsync();
            model.OverduePayments = overduePayments.Count;
            model.OverdueAmount = overduePayments.Sum(p => p.Amount);

            // Pending payments
            var pendingPayments = await _context.Payments
                .Where(p => p.Status == PaymentStatus.Pending && p.DueDate <= DateTime.UtcNow.AddDays(7))
                .ToListAsync();
            model.PendingPayments = pendingPayments.Count;

            // Total revenue
            var paidPayments = await _context.Payments
                .Where(p => p.Status == PaymentStatus.Paid)
                .ToListAsync();
            model.TotalRevenue = paidPayments.Sum(p => p.Amount);

            // This month revenue
            var thisMonthPayments = paidPayments
                .Where(p => p.PaymentDate.HasValue &&
                           p.PaymentDate.Value.Month == DateTime.UtcNow.Month &&
                           p.PaymentDate.Value.Year == DateTime.UtcNow.Year)
                .ToList();
            model.ThisMonthRevenue = thisMonthPayments.Sum(p => p.Amount);

            // Recent activity
            model.RecentActivity = await _context.LockEvents
                .Include(e => e.Device)
                .OrderByDescending(e => e.Timestamp)
                .Take(10)
                .Select(e => new ActivityViewModel
                {
                    Timestamp = e.Timestamp,
                    DeviceModel = e.Device.Model,
                    EventType = e.EventType.ToString(),
                    Reason = e.Reason,
                    IsManual = e.IsManual
                })
                .ToListAsync();

            // Overdue devices
            var devices = await _context.Devices
                .Include(d => d.Customer)
                .Include(d => d.ActivePaymentPlan)
                    .ThenInclude(p => p.Payments)
                .Where(d => d.ActivePaymentPlan != null)
                .ToListAsync();

            model.OverdueDevices = devices
                .Where(d => d.ActivePaymentPlan.Payments.Any(p => p.Status == PaymentStatus.Overdue))
                .Select(d => new OverdueDeviceViewModel
                {
                    DeviceId = d.Id,
                    CustomerName = $"{d.Customer.FirstName} {d.Customer.LastName}",
                    PhoneModel = d.ActivePaymentPlan.PhoneModel,
                    OverdueAmount = d.ActivePaymentPlan.Payments
                        .Where(p => p.Status == PaymentStatus.Overdue)
                        .Sum(p => p.Amount),
                    DaysOverdue = d.ActivePaymentPlan.Payments
                        .Where(p => p.Status == PaymentStatus.Overdue)
                        .Select(p => (DateTime.UtcNow - p.DueDate).Days)
                        .DefaultIfEmpty(0)
                        .Max(),
                    IsLocked = d.IsLocked
                })
                .OrderByDescending(d => d.DaysOverdue)
                .Take(10)
                .ToList();

            return View(model);
        }

        [HttpPost]
        [Authorize(Policy = "ManageDevices")]
        public async Task<IActionResult> LockDevice(Guid deviceId)
        {
            try
            {
                await _commandService.CreateLockCommand(deviceId, "Manual lock by admin");

                var device = await _context.Devices.FindAsync(deviceId);
                if (device != null)
                {
                    device.IsLocked = true;
                    await _context.SaveChangesAsync();
                }

                TempData["Success"] = "Lock command sent successfully";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Failed to lock device: {ex.Message}";
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        [Authorize(Policy = "ManageDevices")]
        public async Task<IActionResult> UnlockDevice(Guid deviceId)
        {
            try
            {
                await _commandService.CreateUnlockCommand(deviceId);

                var device = await _context.Devices.FindAsync(deviceId);
                if (device != null)
                {
                    device.IsLocked = false;
                    await _context.SaveChangesAsync();
                }

                TempData["Success"] = "Unlock command sent successfully";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Failed to unlock device: {ex.Message}";
            }

            return RedirectToAction("Index");
        }

        public IActionResult Error()
        {
            return View();
        }
    }
}
