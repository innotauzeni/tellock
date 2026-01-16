using Domain.Entities;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Web.Services
{
    public interface IUserService
    {
        Task<AdminUser> AuthenticateAsync(string username, string password);
        Task<AdminUser> GetByIdAsync(Guid id);
        Task<AdminUser> GetByUsernameAsync(string username);
        Task<List<AdminUser>> GetAllAsync();
        Task<AdminUser> CreateAsync(AdminUser user, string password);
        Task<bool> UpdateAsync(AdminUser user);
        Task<bool> ChangePasswordAsync(Guid userId, string newPassword);
        Task<bool> DeleteAsync(Guid id);
        Task<List<string>> GetUserPermissionsAsync(Guid userId);
    }
}
