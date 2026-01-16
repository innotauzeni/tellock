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
    [Authorize(Policy = "ViewPhones")]
    public class PhonesController : Controller
    {
        private readonly IApplicationDbContext _context;

        public PhonesController(IApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Phones
        public async Task<IActionResult> Index(string search)
        {
            var query = _context.Devices.AsQueryable();

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(d =>
                    d.Model.Contains(search) ||
                    d.Manufacturer.Contains(search) ||
                    d.IMEI.Contains(search));
            }

            var devices = await query
                .Include(d => d.Customer)
                .OrderByDescending(d => d.RegisteredAt)
                .ToListAsync();

            var model = devices.Select(d => new PhoneViewModel
            {
                Id = d.Id,
                IMEI = d.IMEI,
                AndroidId = d.AndroidId,
                Model = d.Model,
                Manufacturer = d.Manufacturer,
                OsVersion = d.OsVersion,
                Status = d.Status.ToString(),
                IsLocked = d.IsLocked,
                RegisteredAt = d.RegisteredAt,
                CustomerName = d.Customer != null ? $"{d.Customer.FirstName} {d.Customer.LastName}" : "Unassigned",
                HasCustomer = d.Customer != null
            }).ToList();

            ViewBag.Search = search;
            return View(model);
        }

        // GET: Phones/Details/5
        public async Task<IActionResult> Details(Guid id)
        {
            var device = await _context.Devices
                .Include(d => d.Customer)
                .Include(d => d.ActivePaymentPlan)
                    .ThenInclude(p => p.Payments)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (device == null)
                return NotFound();

            var model = new PhoneDetailsViewModel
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
                var paidPayments = device.ActivePaymentPlan.Payments.Where(p => p.Status == PaymentStatus.Paid).ToList();
                var overduePayments = device.ActivePaymentPlan.Payments.Where(p => p.Status == PaymentStatus.Overdue).ToList();

                model.PaymentPlan = new PaymentPlanSummaryViewModel
                {
                    Id = device.ActivePaymentPlan.Id,
                    PhoneModel = device.ActivePaymentPlan.PhoneModel,
                    TotalAmount = device.ActivePaymentPlan.TotalAmount,
                    DepositAmount = device.ActivePaymentPlan.DepositAmount,
                    RemainingAmount = device.ActivePaymentPlan.RemainingAmount,
                    WeeklyAmount = device.ActivePaymentPlan.WeeklyAmount,
                    DurationWeeks = device.ActivePaymentPlan.DurationWeeks,
                    PaidWeeks = paidPayments.Count,
                    OverdueWeeks = overduePayments.Count,
                    Status = device.ActivePaymentPlan.Status.ToString()
                };
            }

            return View(model);
        }

        // GET: Phones/Register
        [Authorize(Policy = "ManagePhones")]
        public IActionResult Register()
        {
            return View();
        }

        // POST: Phones/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "ManagePhones")]
        public async Task<IActionResult> Register(RegisterPhoneViewModel model)
        {
            if (ModelState.IsValid)
            {
                // Check if IMEI already exists
                var exists = await _context.Devices.AnyAsync(d => d.IMEI == model.IMEI);
                if (exists)
                {
                    ModelState.AddModelError("IMEI", "IMEI already registered");
                    return View(model);
                }

                var device = new Device
                {
                    Id = Guid.NewGuid(),
                    IMEI = model.IMEI,
                    AndroidId = model.AndroidId ?? Guid.NewGuid().ToString(),
                    Model = model.Model,
                    Manufacturer = model.Manufacturer,
                    OsVersion = model.OsVersion,
                    Status = DeviceStatus.Registered,
                    RegisteredAt = DateTime.UtcNow,
                    IsLocked = false
                };

                _context.Devices.Add(device);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Phone registered successfully";
                return RedirectToAction(nameof(Details), new { id = device.Id });
            }

            return View(model);
        }

        // GET: Phones/AssignCustomer/5
        [Authorize(Policy = "ManagePhones")]
        public async Task<IActionResult> AssignCustomer(Guid id)
        {
            var device = await _context.Devices.FindAsync(id);
            if (device == null)
                return NotFound();

            if (device.CustomerId != null)
            {
                TempData["Error"] = "Phone already assigned to a customer";
                return RedirectToAction(nameof(Details), new { id });
            }

            var customers = await _context.Customers
                .Where(c => c.Status == CustomerStatus.Active)
                .OrderBy(c => c.FirstName)
                .ToListAsync();

            var model = new AssignCustomerViewModel
            {
                DeviceId = id,
                DeviceModel = device.Model,
                Customers = customers.Select(c => new CustomerOption
                {
                    Id = c.Id,
                    Name = $"{c.FirstName} {c.LastName}",
                    PhoneNumber = c.PhoneNumber
                }).ToList()
            };

            return View(model);
        }

        // POST: Phones/AssignCustomer
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "ManagePhones")]
        public async Task<IActionResult> AssignCustomer(AssignCustomerViewModel model)
        {
            if (ModelState.IsValid)
            {
                var device = await _context.Devices.FindAsync(model.DeviceId);
                if (device == null)
                    return NotFound();

                device.CustomerId = model.CustomerId;
                device.Status = DeviceStatus.Active;
                await _context.SaveChangesAsync();

                TempData["Success"] = "Customer assigned successfully";
                return RedirectToAction(nameof(Details), new { id = device.Id });
            }

            // Reload customers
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
    }
}
