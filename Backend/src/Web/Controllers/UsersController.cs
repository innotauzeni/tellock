using Application.Interfaces;
using Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Web.Models;

namespace Web.Controllers
{
    [Authorize(Policy = "AdminOnly")]
    public class UsersController : Controller
    {
        private readonly IApplicationDbContext _context;

        public UsersController(IApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Users
        public async Task<IActionResult> Index()
        {
            var users = await _context.AdminUsers
                .OrderBy(u => u.Username)
                .ToListAsync();

            var model = users.Select(u => new UserViewModel
            {
                Id = u.Id,
                Username = u.Username,
                Email = u.Email,
                Role = u.Role,
                IsActive = u.IsActive,
                CreatedAt = u.CreatedAt,
                LastLogin = u.LastLogin
            }).ToList();

            return View(model);
        }

        // GET: Users/Create
        public IActionResult Create()
        {
            return View(new CreateUserViewModel());
        }

        // POST: Users/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateUserViewModel model)
        {
            if (ModelState.IsValid)
            {
                // Check if username exists
                var exists = await _context.AdminUsers.AnyAsync(u => u.Username == model.Username);
                if (exists)
                {
                    ModelState.AddModelError("Username", "Username already exists");
                    return View(model);
                }

                // Check if email exists
                var emailExists = await _context.AdminUsers.AnyAsync(u => u.Email == model.Email);
                if (emailExists)
                {
                    ModelState.AddModelError("Email", "Email already exists");
                    return View(model);
                }

                var user = new AdminUser
                {
                    Id = Guid.NewGuid(),
                    Username = model.Username,
                    Email = model.Email,
                    PasswordHash = HashPassword(model.Password),
                    Role = model.Role,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };

                _context.AdminUsers.Add(user);
                await _context.SaveChangesAsync();

                TempData["Success"] = "User created successfully";
                return RedirectToAction(nameof(Index));
            }

            return View(model);
        }

        // GET: Users/Edit/5
        public async Task<IActionResult> Edit(Guid id)
        {
            var user = await _context.AdminUsers.FindAsync(id);
            if (user == null)
                return NotFound();

            var model = new EditUserViewModel
            {
                Id = user.Id,
                Username = user.Username,
                Email = user.Email,
                Role = user.Role,
                IsActive = user.IsActive
            };

            return View(model);
        }

        // POST: Users/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Guid id, EditUserViewModel model)
        {
            if (id != model.Id)
                return NotFound();

            if (ModelState.IsValid)
            {
                var user = await _context.AdminUsers.FindAsync(id);
                if (user == null)
                    return NotFound();

                // Check if username is taken by another user
                var usernameExists = await _context.AdminUsers
                    .AnyAsync(u => u.Username == model.Username && u.Id != id);
                if (usernameExists)
                {
                    ModelState.AddModelError("Username", "Username already exists");
                    return View(model);
                }

                // Check if email is taken by another user
                var emailExists = await _context.AdminUsers
                    .AnyAsync(u => u.Email == model.Email && u.Id != id);
                if (emailExists)
                {
                    ModelState.AddModelError("Email", "Email already exists");
                    return View(model);
                }

                user.Username = model.Username;
                user.Email = model.Email;
                user.Role = model.Role;
                user.IsActive = model.IsActive;

                await _context.SaveChangesAsync();

                TempData["Success"] = "User updated successfully";
                return RedirectToAction(nameof(Index));
            }

            return View(model);
        }

        // GET: Users/ChangePassword/5
        public async Task<IActionResult> ChangePassword(Guid id)
        {
            var user = await _context.AdminUsers.FindAsync(id);
            if (user == null)
                return NotFound();

            var model = new ChangePasswordViewModel
            {
                UserId = id
            };

            ViewBag.Username = user.Username;
            return View(model);
        }

        // POST: Users/ChangePassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = await _context.AdminUsers.FindAsync(model.UserId);
                if (user == null)
                    return NotFound();

                user.PasswordHash = HashPassword(model.NewPassword);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Password changed successfully";
                return RedirectToAction(nameof(Index));
            }

            var userForView = await _context.AdminUsers.FindAsync(model.UserId);
            ViewBag.Username = userForView?.Username;
            return View(model);
        }

        // POST: Users/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(Guid id)
        {
            var user = await _context.AdminUsers.FindAsync(id);
            if (user == null)
                return NotFound();

            // Prevent deleting yourself
            if (user.Username == User.Identity.Name)
            {
                TempData["Error"] = "Cannot delete your own account";
                return RedirectToAction(nameof(Index));
            }

            // Soft delete - just deactivate
            user.IsActive = false;
            await _context.SaveChangesAsync();

            TempData["Success"] = "User deactivated successfully";
            return RedirectToAction(nameof(Index));
        }

        private string HashPassword(string password)
        {
            using var sha256 = SHA256.Create();
            var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToBase64String(hashedBytes);
        }
    }
}
