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
    public class DevicesModel : PageModel
    {
        private readonly IApplicationDbContext _context;
        private readonly ICommandService _commandService;

        public DevicesModel(IApplicationDbContext context, ICommandService commandService)
        {
            _context = context;
            _commandService = commandService;
        }

        public List<DeviceDto> Devices { get; set; }

        public async Task OnGetAsync()
        {
            var devices = await _context.Devices
                .Include(d => d.Customer)
                .OrderByDescending(d => d.RegisteredAt)
                .ToListAsync();

            Devices = devices.Select(d => new DeviceDto
            {
                Id = d.Id,
                IMEI = d.IMEI,
                Model = d.Model,
                CustomerName = d.Customer != null ? $"{d.Customer.FirstName} {d.Customer.LastName}" : "N/A",
                Status = d.Status.ToString(),
                IsLocked = d.IsLocked,
                LastCheckIn = d.LastCheckIn
            }).ToList();
        }

        public async Task<IActionResult> OnPostLockAsync(Guid deviceId)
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

            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostUnlockAsync(Guid deviceId)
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

            return RedirectToPage();
        }
    }

    public class DeviceDto
    {
        public Guid Id { get; set; }
        public string IMEI { get; set; }
        public string Model { get; set; }
        public string CustomerName { get; set; }
        public string Status { get; set; }
        public bool IsLocked { get; set; }
        public DateTime? LastCheckIn { get; set; }
    }
}
