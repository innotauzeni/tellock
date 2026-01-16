using Application.Interfaces;
using Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Web.Services
{
    public class UserService : IUserService
    {
        private readonly IApplicationDbContext _context;
        private readonly IPasswordHasher<AdminUser> _passwordHasher;
        private readonly IPermissionService _permissionService;

        public UserService(
            IApplicationDbContext context,
            IPasswordHasher<AdminUser> passwordHasher,
            IPermissionService permissionService)
        {
            _context = context;
            _passwordHasher = passwordHasher;
            _permissionService = permissionService;
        }

        public async Task<AdminUser> AuthenticateAsync(string username, string password)
        {
            var user = await _context.AdminUsers
                .FirstOrDefaultAsync(u => u.Username == username && u.IsActive);

            if (user == null)
                return null;

            var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);

            if (result == PasswordVerificationResult.Success)
            {
                user.LastLogin = DateTime.UtcNow;
                await _context.SaveChangesAsync();
                return user;
            }

            return null;
        }

        public async Task<AdminUser> GetByIdAsync(Guid id)
        {
            return await _context.AdminUsers.FindAsync(id);
        }

        public async Task<AdminUser> GetByUsernameAsync(string username)
        {
            return await _context.AdminUsers
                .FirstOrDefaultAsync(u => u.Username == username);
        }

        public async Task<List<AdminUser>> GetAllAsync()
        {
            return await _context.AdminUsers
                .OrderBy(u => u.Username)
                .ToListAsync();
        }

        public async Task<AdminUser> CreateAsync(AdminUser user, string password)
        {
            user.Id = Guid.NewGuid();
            user.PasswordHash = _passwordHasher.HashPassword(user, password);
            user.CreatedAt = DateTime.UtcNow;
            user.IsActive = true;

            _context.AdminUsers.Add(user);
            await _context.SaveChangesAsync();

            return user;
        }

        public async Task<bool> UpdateAsync(AdminUser user)
        {
            var existing = await _context.AdminUsers.FindAsync(user.Id);
            if (existing == null)
                return false;

            existing.FullName = user.FullName;
            existing.Email = user.Email;
            existing.Role = user.Role;
            existing.IsActive = user.IsActive;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> ChangePasswordAsync(Guid userId, string newPassword)
        {
            var user = await _context.AdminUsers.FindAsync(userId);
            if (user == null)
                return false;

            user.PasswordHash = _passwordHasher.HashPassword(user, newPassword);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            var user = await _context.AdminUsers.FindAsync(id);
            if (user == null)
                return false;

            user.IsActive = false;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<List<string>> GetUserPermissionsAsync(Guid userId)
        {
            var user = await _context.AdminUsers.FindAsync(userId);
            if (user == null)
                return new List<string>();

            return _permissionService.GetPermissionsForRole(user.Role);
        }
    }
}
