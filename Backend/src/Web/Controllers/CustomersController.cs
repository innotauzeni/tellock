using Application.Commands;
using Application.Interfaces;
using Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using Web.Models;

namespace Web.Controllers
{
    [Authorize(Policy = "ViewCustomers")]
    public class CustomersController : Controller
    {
        private readonly IApplicationDbContext _context;
        private readonly IMediator _mediator;

        public CustomersController(IApplicationDbContext context, IMediator mediator)
        {
            _context = context;
            _mediator = mediator;
        }

        // GET: Customers
        public async Task<IActionResult> Index(string search, string status)
        {
            var query = _context.Customers
                .Include(c => c.Devices)
                .AsQueryable();

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(c =>
                    c.FirstName.Contains(search) ||
                    c.LastName.Contains(search) ||
                    c.PhoneNumber.Contains(search) ||
                    c.Email.Contains(search));
            }

            if (!string.IsNullOrEmpty(status))
            {
                var statusEnum = Enum.Parse<CustomerStatus>(status);
                query = query.Where(c => c.Status == statusEnum);
            }

            var customers = await query
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();

            var model = customers.Select(c => new CustomerViewModel
            {
                Id = c.Id,
                FirstName = c.FirstName,
                LastName = c.LastName,
                PhoneNumber = c.PhoneNumber,
                Email = c.Email,
                NationalId = c.NationalId,
                Status = c.Status.ToString(),
                CreatedAt = c.CreatedAt,
                DeviceCount = c.Devices?.Count ?? 0
            }).ToList();

            ViewBag.Search = search;
            ViewBag.Status = status;

            return View(model);
        }

        // GET: Customers/Details/5
        public async Task<IActionResult> Details(Guid id)
        {
            var customer = await _context.Customers
                .Include(c => c.Devices)
                    .ThenInclude(d => d.ActivePaymentPlan)
                        .ThenInclude(p => p.Payments)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (customer == null)
                return NotFound();

            var model = new CustomerDetailsViewModel
            {
                Id = customer.Id,
                FirstName = customer.FirstName,
                LastName = customer.LastName,
                PhoneNumber = customer.PhoneNumber,
                Email = customer.Email,
                NationalId = customer.NationalId,
                Status = customer.Status.ToString(),
                CreatedAt = customer.CreatedAt,
                Devices = customer.Devices.Select(d => new DeviceViewModel
                {
                    Id = d.Id,
                    IMEI = d.IMEI,
                    Model = d.Model,
                    Status = d.Status.ToString(),
                    IsLocked = d.IsLocked,
                    HasActivePaymentPlan = d.ActivePaymentPlan != null,
                    PaymentPlanStatus = d.ActivePaymentPlan?.Status.ToString()
                }).ToList()
            };

            return View(model);
        }

        // GET: Customers/Create
        [Authorize(Policy = "ManageCustomers")]
        public IActionResult Create()
        {
            return View();
        }

        // POST: Customers/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "ManageCustomers")]
        public async Task<IActionResult> Create(CreateCustomerViewModel model)
        {
            if (ModelState.IsValid)
            {
                // Check if phone number already exists
                var exists = await _context.Customers
                    .AnyAsync(c => c.PhoneNumber == model.PhoneNumber);

                if (exists)
                {
                    ModelState.AddModelError("PhoneNumber", "Phone number already exists");
                    return View(model);
                }

                var customer = new Customer
                {
                    Id = Guid.NewGuid(),
                    FirstName = model.FirstName,
                    LastName = model.LastName,
                    PhoneNumber = model.PhoneNumber,
                    Email = model.Email,
                    NationalId = model.NationalId,
                    CreatedAt = DateTime.UtcNow,
                    Status = CustomerStatus.Active
                };

                _context.Customers.Add(customer);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Customer created successfully";
                return RedirectToAction(nameof(Details), new { id = customer.Id });
            }

            return View(model);
        }

        // GET: Customers/Edit/5
        [Authorize(Policy = "ManageCustomers")]
        public async Task<IActionResult> Edit(Guid id)
        {
            var customer = await _context.Customers.FindAsync(id);
            if (customer == null)
                return NotFound();

            var model = new EditCustomerViewModel
            {
                Id = customer.Id,
                FirstName = customer.FirstName,
                LastName = customer.LastName,
                PhoneNumber = customer.PhoneNumber,
                Email = customer.Email,
                NationalId = customer.NationalId,
                Status = customer.Status
            };

            return View(model);
        }

        // POST: Customers/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "ManageCustomers")]
        public async Task<IActionResult> Edit(Guid id, EditCustomerViewModel model)
        {
            if (id != model.Id)
                return NotFound();

            if (ModelState.IsValid)
            {
                var customer = await _context.Customers.FindAsync(id);
                if (customer == null)
                    return NotFound();

                customer.FirstName = model.FirstName;
                customer.LastName = model.LastName;
                customer.PhoneNumber = model.PhoneNumber;
                customer.Email = model.Email;
                customer.NationalId = model.NationalId;
                customer.Status = model.Status;

                await _context.SaveChangesAsync();

                TempData["Success"] = "Customer updated successfully";
                return RedirectToAction(nameof(Details), new { id = customer.Id });
            }

            return View(model);
        }

        // POST: Customers/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> Delete(Guid id)
        {
            var customer = await _context.Customers
                .Include(c => c.Devices)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (customer == null)
                return NotFound();

            if (customer.Devices.Any())
            {
                TempData["Error"] = "Cannot delete customer with associated devices";
                return RedirectToAction(nameof(Details), new { id });
            }

            customer.Status = CustomerStatus.Suspended;
            await _context.SaveChangesAsync();

            TempData["Success"] = "Customer suspended successfully";
            return RedirectToAction(nameof(Index));
        }

        // GET: Customers/CreatePaymentPlan/5
        [Authorize(Policy = "ManageCustomers")]
        public async Task<IActionResult> CreatePaymentPlan(Guid id)
        {
            var customer = await _context.Customers
                .Include(c => c.Devices)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (customer == null)
                return NotFound();

            var availableDevices = customer.Devices
                .Where(d => d.ActivePaymentPlanId == null)
                .ToList();

            var model = new CreatePaymentPlanViewModel
            {
                CustomerId = customer.Id,
                CustomerName = $"{customer.FirstName} {customer.LastName}",
                AvailableDevices = availableDevices.Select(d => new DeviceOption
                {
                    Id = d.Id,
                    IMEI = d.IMEI,
                    Model = d.Model
                }).ToList()
            };

            return View(model);
        }

        // POST: Customers/CreatePaymentPlan
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "ManageCustomers")]
        public async Task<IActionResult> CreatePaymentPlan(CreatePaymentPlanViewModel model)
        {
            if (ModelState.IsValid)
            {
                var command = new CreatePaymentPlanCommand
                {
                    CustomerId = model.CustomerId,
                    DeviceId = model.DeviceId,
                    PhoneModel = model.PhoneModel,
                    TotalAmount = model.TotalAmount,
                    DepositAmount = model.DepositAmount,
                    DurationWeeks = model.DurationWeeks,
                    GracePeriodHours = model.GracePeriodHours
                };

                var result = await _mediator.Send(command);

                if (result.Success)
                {
                    TempData["Success"] = "Payment plan created successfully";
                    return RedirectToAction(nameof(Details), new { id = model.CustomerId });
                }

                ModelState.AddModelError("", result.Message);
            }

            // Reload available devices
            var customer = await _context.Customers
                .Include(c => c.Devices)
                .FirstOrDefaultAsync(c => c.Id == model.CustomerId);

            model.AvailableDevices = customer.Devices
                .Where(d => d.ActivePaymentPlanId == null)
                .Select(d => new DeviceOption
                {
                    Id = d.Id,
                    IMEI = d.IMEI,
                    Model = d.Model
                }).ToList();

            return View(model);
        }
    }
}
