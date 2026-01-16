using Domain.Entities;
using System.Collections.Generic;
using System.Linq;

namespace Web.Services
{
    public class PermissionService : IPermissionService
    {
        private readonly Dictionary<AdminRole, List<string>> _rolePermissions = new()
        {
            {
                AdminRole.Admin, new List<string>
                {
                    "ViewDashboard",
                    "ViewDevices", "ManageDevices", "LockDevices", "UnlockDevices",
                    "ViewCustomers", "ManageCustomers",
                    "ViewPayments", "ManagePayments", "ConfirmPayments",
                    "ViewPhones", "ManagePhones",
                    "ViewReports", "ExportReports",
                    "ViewUsers", "ManageUsers",
                    "ViewSettings", "ManageSettings"
                }
            },
            {
                AdminRole.Manager, new List<string>
                {
                    "ViewDashboard",
                    "ViewDevices", "ManageDevices", "LockDevices", "UnlockDevices",
                    "ViewCustomers", "ManageCustomers",
                    "ViewPayments", "ManagePayments", "ConfirmPayments",
                    "ViewPhones", "ManagePhones",
                    "ViewReports"
                }
            },
            {
                AdminRole.Support, new List<string>
                {
                    "ViewDashboard",
                    "ViewDevices",
                    "ViewCustomers",
                    "ViewPayments", "ConfirmPayments",
                    "ViewPhones"
                }
            }
        };

        public List<string> GetPermissionsForRole(AdminRole role)
        {
            return _rolePermissions.ContainsKey(role)
                ? _rolePermissions[role]
                : new List<string>();
        }

        public List<string> GetAllPermissions()
        {
            return _rolePermissions.Values
                .SelectMany(p => p)
                .Distinct()
                .OrderBy(p => p)
                .ToList();
        }

        public bool HasPermission(AdminRole role, string permission)
        {
            return _rolePermissions.ContainsKey(role) &&
                   _rolePermissions[role].Contains(permission);
        }
    }
}
