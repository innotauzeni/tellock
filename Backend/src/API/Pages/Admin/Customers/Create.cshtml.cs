using Application.Commands;
using Application.Interfaces;
using Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace Backend.Pages.Admin.Customers
{
    public class CreateModel : PageModel
    {
        private readonly IApplicationDbContext _context;
        private readonly IMediator _mediator;

        public CreateModel(IApplicationDbContext context, IMediator mediator)
        {
            _context = context;
            _mediator = mediator;
        }

        [BindProperty]
        public InputModel Input { get; set; }

        public List<DeviceOption> AvailableDevices { get; set; }

        public async Task OnGetAsync()
        {
            // Get devices without active payment plans
            var devices = await _context.Devices
                .Where(d => d.ActivePaymentPlanId == null)
                .ToListAsync();

            AvailableDevices = devices.Select(d => new DeviceOption
            {
                Id = d.Id,
                IMEI = d.IMEI,
                Model = d.Model
            }).ToList();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                await OnGetAsync();
                return Page();
            }

            try
            {
                // Create customer
                var customer = new Customer
                {
                    Id = Guid.NewGuid(),
                    FirstName = Input.FirstName,
                    LastName = Input.LastName,
                    PhoneNumber = Input.PhoneNumber,
                    Email = Input.Email,
                    NationalId = Input.NationalId,
                    CreatedAt = DateTime.UtcNow,
                    Status = CustomerStatus.Active
                };

                _context.Customers.Add(customer);

                // Update device
                var device = await _context.Devices.FindAsync(Input.DeviceId);
                if (device == null)
                {
                    TempData["Error"] = "Device not found";
                    await OnGetAsync();
                    return Page();
                }

                device.CustomerId = customer.Id;

                await _context.SaveChangesAsync();

                // Create payment plan
                var command = new CreatePaymentPlanCommand
                {
                    CustomerId = customer.Id,
                    DeviceId = Input.DeviceId,
                    PhoneModel = Input.PhoneModel,
                    TotalAmount = Input.TotalAmount,
                    DepositAmount = Input.DepositAmount,
                    DurationWeeks = Input.DurationWeeks,
                    GracePeriodHours = Input.GracePeriodHours
                };

                var result = await _mediator.Send(command);

                if (result.Success)
                {
                    TempData["Success"] = "Customer and payment plan created successfully!";
                    return RedirectToPage("/Admin/Customers");
                }
                else
                {
                    TempData["Error"] = result.Message;
                    await OnGetAsync();
                    return Page();
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error: {ex.Message}";
                await OnGetAsync();
                return Page();
            }
        }

        public class InputModel
        {
            [Required]
            public string FirstName { get; set; }

            [Required]
            public string LastName { get; set; }

            [Required]
            public string PhoneNumber { get; set; }

            public string Email { get; set; }

            public string NationalId { get; set; }

            [Required]
            public Guid DeviceId { get; set; }

            [Required]
            public string PhoneModel { get; set; }

            [Required]
            [Range(0.01, 100000)]
            public decimal TotalAmount { get; set; }

            [Required]
            [Range(0.01, 100000)]
            public decimal DepositAmount { get; set; }

            [Required]
            [Range(1, 52)]
            public int DurationWeeks { get; set; } = 9;

            [Required]
            [Range(0, 168)]
            public int GracePeriodHours { get; set; } = 48;
        }

        public class DeviceOption
        {
            public Guid Id { get; set; }
            public string IMEI { get; set; }
            public string Model { get; set; }
        }
    }
}
