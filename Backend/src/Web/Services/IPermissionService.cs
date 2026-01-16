using Domain.Entities;
using System.Collections.Generic;

namespace Web.Services
{
    public interface IPermissionService
    {
        List<string> GetPermissionsForRole(AdminRole role);
        List<string> GetAllPermissions();
        bool HasPermission(AdminRole role, string permission);
    }
}
