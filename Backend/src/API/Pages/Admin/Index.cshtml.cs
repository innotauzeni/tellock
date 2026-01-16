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
    public class IndexModel : PageModel
    {
        private readonly IApplicationDbContext _context;
        private readonly ICommandService _commandService;

        public IndexModel(IApplicationDbContext context, ICommandService commandService)
        {
            _context = context;
            _commandService = commandService;
        }

        public int TotalDevices { get; set; }
        public int ActiveDevices { get; set; }
        public int LockedDevices { get; set; }
        public int OverduePayments { get; set; }
        public List<OverdueDeviceDto> OverdueDevices { get; set; }
        public List<ActivityDto> RecentActivity { get; set; }

        public async Task OnGetAsync()
        {
            // Statistics
            TotalDevices = await _context.Devices.CountAsync();
            ActiveDevices = await _context.Devices.CountAsync(d => d.Status == DeviceStatus.Active);
            LockedDevices = await _context.Devices.CountAsync(d => d.IsLocked);

            // Overdue payments
            var overduePaymentsList = await _context.Payments
                .Where(p => p.Status == PaymentStatus.Overdue)
                .ToListAsync();
            OverduePayments = overduePaymentsList.Count;

            // Overdue devices
            var devices = await _context.Devices
                .Include(d => d.Customer)
                .Include(d => d.ActivePaymentPlan)
                    .ThenInclude(p => p.Payments)
                .Where(d => d.ActivePaymentPlan != null)
                .ToListAsync();

            OverdueDevices = new List<OverdueDeviceDto>();
            foreach (var device in devices)
            {
                var overduePayments = device.ActivePaymentPlan.Payments
                    .Where(p => p.Status == PaymentStatus.Overdue)
                    .ToList();

                if (overduePayments.Any())
                {
                    var oldestOverdue = overduePayments.OrderBy(p => p.DueDate).First();
                    OverdueDevices.Add(new OverdueDeviceDto
                    {
                        DeviceId = device.Id,
                        CustomerName = $"{device.Customer.FirstName} {device.Customer.LastName}",
                        PhoneModel = device.ActivePaymentPlan.PhoneModel,
                        OverdueAmount = overduePayments.Sum(p => p.Amount),
                        DaysOverdue = (DateTime.UtcNow - oldestOverdue.DueDate).Days,
                        IsLocked = device.IsLocked
                    });
                }
            }

            // Recent activity
            var recentEvents = await _context.LockEvents
                .Include(e => e.Device)
                .OrderByDescending(e => e.Timestamp)
                .Take(10)
                .ToListAsync();

            RecentActivity = recentEvents.Select(e => new ActivityDto
            {
                Timestamp = e.Timestamp,
                DeviceModel = e.Device.Model,
                EventType = e.EventType.ToString(),
                Reason = e.Reason
            }).ToList();
        }

        public async Task<IActionResult> OnPostLockDeviceAsync(Guid deviceId)
        {
            try
            {
                await _commandService.CreateLockCommand(deviceId, "Manual lock by admin");
                TempData["Success"] = "Lock command sent to device";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Failed to lock device: {ex.Message}";
            }

            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostUnlockDeviceAsync(Guid deviceId)
        {
            try
            {
                await _commandService.CreateUnlockCommand(deviceId);
                TempData["Success"] = "Unlock command sent to device";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Failed to unlock device: {ex.Message}";
            }

            return RedirectToPage();
        }
    }

    public class OverdueDeviceDto
    {
        public Guid DeviceId { get; set; }
        public string CustomerName { get; set; }
        public string PhoneModel { get; set; }
        public decimal OverdueAmount { get; set; }
        public int DaysOverdue { get; set; }
        public bool IsLocked { get; set; }
    }

    public class ActivityDto
    {
        public DateTime Timestamp { get; set; }
        public string DeviceModel { get; set; }
        public string EventType { get; set; }
        public string Reason { get; set; }
    }
}
