using FruitBilling.Web.Data;
using FruitBilling.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Reflection;

namespace FruitBilling.Web.Services
{
    public interface IPermissionService
    {
        Task<bool> CanViewFieldAsync(string userId, string resource, string field, object? record = null);
        Task<bool> CanEditFieldAsync(string userId, string resource, string field, object? record = null, object? newValue = null);
        Task<bool> CanApproveAsync(string userId, string resource, object? record = null);
        Task<bool> CanCancelAsync(string userId, string resource, object? record = null);
        Task<bool> CanDeleteAsync(string userId, string resource, object? record = null);
        Task<Dictionary<string, bool>> GetEditableFieldsAsync(string userId, string resource, object record);
        Task<IQueryable<T>> FilterQueryAsync<T>(IQueryable<T> query, string userId, string resource) where T : class;
        Task<bool> CanUserImportAsync(string userId, string resource);
    }

    public class PermissionService : IPermissionService
    {
        private readonly AppDbContext _db;
        private readonly UserManager<IdentityUser> _userManager;

        public PermissionService(AppDbContext db, UserManager<IdentityUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        private async Task<(List<string> RoleIds, bool IsManager)> GetUserRolesAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return (new List<string>(), false);

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return (new List<string>(), false);

            var roleNames = await _userManager.GetRolesAsync(user);
            if (roleNames.Count == 0)
                return (new List<string>(), false);

            var roleIds = await _db.Roles
                .Where(r => r.Name != null && roleNames.Contains(r.Name))
                .Select(r => r.Id)
                .ToListAsync();

            return (roleIds, roleNames.Contains("Manager"));
        }

        private async Task<List<string>> GetAccessLevelsAsync(
            string userId, string resource, string field)
        {
            var (roleIds, _) = await GetUserRolesAsync(userId);

            if (roleIds.Count == 0)
                return new List<string>();

            var permissionFields = new List<(string RoleId, string FieldName)>();

            foreach (var roleId in roleIds)
            {
                var permissionField = field;

                // سازگاری با مجوزهای قدیمی ProductType
                if (field == "VarietyId" &&
                    (resource == "ExitPermits" || resource == "SortingExitPermits"))
                {
                    var hasVarietyPermission = await _db.RolePermissions.AnyAsync(p =>
                        p.RoleId == roleId &&
                        p.ResourceName == resource &&
                        p.FieldName == "VarietyId");

                    permissionField = hasVarietyPermission
                        ? "VarietyId"
                        : "ProductType";
                }

                permissionFields.Add((roleId, permissionField));
            }

            var result = new List<string>();

            foreach (var item in permissionFields)
            {
                var access = await _db.RolePermissions
                    .Where(p =>
                        p.RoleId == item.RoleId &&
                        p.ResourceName == resource &&
                        p.FieldName == item.FieldName)
                    .Select(p => p.AccessLevel)
                    .FirstOrDefaultAsync();

                if (access != null)
                    result.Add(access);
            }

            return result;
        }

        private async Task<List<RolePermission>> GetRelevantPermissionsAsync(
            string userId, string resource, string field)
        {
            var (roleIds, _) = await GetUserRolesAsync(userId);

            if (roleIds.Count == 0)
                return new List<RolePermission>();

            var fields = field == "VarietyId" &&
                         (resource == "ExitPermits" || resource == "SortingExitPermits")
                ? new[] { "VarietyId", "ProductType" }
                : new[] { field };

            return await _db.RolePermissions
                .Include(p => p.RowConditions)
                .Where(p =>
                    roleIds.Contains(p.RoleId) &&
                    p.ResourceName == resource &&
                    p.FieldName != null &&
                    fields.Contains(p.FieldName))
                .ToListAsync();
        }

        private async Task<bool> AreRowConditionsSatisfiedAsync(
            string userId, string resource, string field, object record,
            string? fieldToReplace = null, object? newValue = null)
        {
            var permissions = await GetRelevantPermissionsAsync(userId, resource, field);

            foreach (var permission in permissions)
            {
                if (permission.RowConditions == null ||
                    permission.RowConditions.Count == 0)
                    continue;

                var passed = fieldToReplace == null
                    ? EvaluateConditions(permission.RowConditions, record)
                    : EvaluateConditionsWithNewValue(
                        permission.RowConditions, record, fieldToReplace, newValue);

                // محدودیت هر نقش باید رعایت شود.
                if (!passed)
                    return false;
            }

            return true;
        }

        public async Task<bool> CanApproveAsync(
    string userId,
    string resource,
    object? record = null)
{
    var (roleIds, isManager) = await GetUserRolesAsync(userId);

    if (roleIds.Count == 0)
        return false;

    var accesses = await GetAccessLevelsAsync(
        userId, resource, "Action_Approve");

    if (!isManager && !accesses.Any(a => a == "Edit"))
        return false;

    if (record != null)
    {
        var conditionsSatisfied = await AreRowConditionsSatisfiedAsync(
            userId, resource, "Action_Approve", record);

        if (!conditionsSatisfied)
            return false;

        var isLocked = await IsFieldLockedAsync(
            resource, "Action_Approve", record);

        if (isLocked)
            return false;
    }

    return true;
}public async Task<bool> CanDeleteAsync(
            string userId, string resource, object? record = null)
        {
            var (roleIds, isManager) = await GetUserRolesAsync(userId);

            if (roleIds.Count == 0)
                return false;

            var accesses = await GetAccessLevelsAsync(
                userId, resource, "Action_Delete");

            if (!isManager && !accesses.Any(a => a == "Delete"))
                return false;

            if (record != null)
            {
                if (!await AreRowConditionsSatisfiedAsync(
                    userId, resource, "Action_Delete", record))
                    return false;

                if (await IsFieldLockedAsync(
                    resource, "Action_Delete", record))
                    return false;
            }

            return true;
        }

        public async Task<bool> CanCancelAsync(
            string userId, string resource, object? record = null)
        {
            var (roleIds, isManager) = await GetUserRolesAsync(userId);

            if (roleIds.Count == 0)
                return false;

            var accesses = await GetAccessLevelsAsync(
                userId, resource, "Action_Cancel");

            if (!isManager && !accesses.Any(a => a == "Cancel"))
                return false;

            if (record != null)
            {
                if (!await AreRowConditionsSatisfiedAsync(
                    userId, resource, "Action_Cancel", record))
                    return false;

                if (await IsFieldLockedAsync(
                    resource, "Action_Cancel", record))
                    return false;
            }

            return true;
        }

        public async Task<bool> CanViewFieldAsync(
            string userId, string resource, string field, object? record = null)
        {
            var accesses = await GetAccessLevelsAsync(userId, resource, field);

            // دسترسی مشاهده یا ویرایش در حداقل یک نقش کافی است.
            if (!accesses.Any(a => a == "View" || a == "Edit"))
                return false;

            if (record != null &&
                !await AreRowConditionsSatisfiedAsync(
                    userId, resource, field, record))
                return false;

            return true;
        }

        public async Task<bool> CanEditFieldAsync(
            string userId, string resource, string field,
            object? record = null, object? newValue = null)
        {
            var accesses = await GetAccessLevelsAsync(userId, resource, field);

            // ویرایش باید در حداقل یک نقش صریحاً مجاز باشد.
            if (!accesses.Any(a => a == "Edit"))
                return false;

            if (record != null)
            {
                if (!await AreRowConditionsSatisfiedAsync(
                    userId, resource, field, record))
                    return false;

                if (newValue != null &&
                    !await AreRowConditionsSatisfiedAsync(
                        userId, resource, field, record, field, newValue))
                    return false;

                if (await IsFieldLockedAsync(resource, field, record))
                    return false;
            }

            return true;
        }

        public async Task<Dictionary<string, bool>> GetEditableFieldsAsync(
            string userId, string resource, object record)
        {
            var result = new Dictionary<string, bool>();

            var fields = resource switch
            {
                "ExitPermits" => new[]
                {
                    "PermitNumber", "Date", "FarmId", "PlotId",
                    "ProductType", "VarietyId", "HarvestMethod",
                    "BasketCount", "BasketType", "Destination",
                    "VehiclePlate", "DriverName", "ContractorName",
                    "Description", "TicketNo_Mزرعه",
                    "EmptyWeight_Mزرعه", "GrossWeight_Mزرعه",
                    "NetWeight_Mزرعه", "Action_Approve"
                },
                "SortingExitPermits" => new[]
                {
                    "PermitNumber", "Date", "BasketCount",
                    "ProductType", "VarietyId", "Grade", "FarmName",
                    "VehiclePlate", "Destination", "SaleType",
                    "Source", "SortingContractor", "MovementType",
                    "Description", "TicketNo_Sort",
                    "BasketCount_Sort", "EmptyWeight_Sort",
                    "GrossWeight_Sort", "Action_Approve"
                },
                _ => Array.Empty<string>()
            };

            foreach (var field in fields)
                result[field] = await CanEditFieldAsync(
                    userId, resource, field, record);

            return result;
        }

        public async Task<IQueryable<T>> FilterQueryAsync<T>(
            IQueryable<T> query, string userId, string resource) where T : class
        {
            return query;
        }

        public async Task<bool> CanUserImportAsync(
            string userId, string resource)
        {
            var (roleIds, isManager) = await GetUserRolesAsync(userId);

            if (roleIds.Count == 0)
                return false;

            if (isManager)
                return true;

            return await _db.UserImportPermissions
                .AnyAsync(p =>
                    p.UserId == userId &&
                    p.ResourceName == resource &&
                    p.CanImport);
        }

        private bool EvaluateConditions(
            List<RowCondition> conditions, object record)
        {
            var result = true;
            string currentLogic = "AND";

            foreach (var cond in conditions)
            {
                var value = GetPropertyValue(record, cond.FieldName);
                var condResult = EvaluateCondition(
                    value, cond.Operator, cond.Value);

                result = currentLogic == "AND"
                    ? result && condResult
                    : result || condResult;

                currentLogic = cond.LogicType;
            }

            return result;
        }

        private bool EvaluateConditionsWithNewValue(
            List<RowCondition> conditions,
            object record,
            string field,
            object? newValue)
        {
            var result = true;
            string currentLogic = "AND";

            foreach (var cond in conditions)
            {
                var value = string.Equals(
                    cond.FieldName, field,
                    StringComparison.OrdinalIgnoreCase)
                    ? newValue
                    : GetPropertyValue(record, cond.FieldName);

                var condResult = EvaluateCondition(
                    value, cond.Operator, cond.Value);

                result = currentLogic == "AND"
                    ? result && condResult
                    : result || condResult;

                currentLogic = cond.LogicType;
            }

            return result;
        }

        private bool EvaluateCondition(
            object? value, string op, string? condValue)
        {
            var strValue = value?.ToString() ?? "";
            var strCond = condValue ?? "";

            switch (op)
            {
                case "Equals":
                    return strValue == strCond;

                case "NotEquals":
                    return strValue != strCond;

                case "Contains":
                    return strValue.Contains(strCond);

                case "In":
                    return strCond.Split(',')
                        .Select(s => s.Trim())
                        .Contains(strValue);

                case "NotIn":
                    return !strCond.Split(',')
                        .Select(s => s.Trim())
                        .Contains(strValue);

                case "IsNull":
                    return value == null;

                case "IsNotNull":
                    return value != null;

                default:
                    return true;
            }
        }

        private async Task<bool> IsFieldLockedAsync(
            string resource, string field, object record)
        {
            // قفل قدیمی ProductType باید برای VarietyId نیز اعمال شود.
            var fields = field == "VarietyId" &&
                         (resource == "ExitPermits" ||
                          resource == "SortingExitPermits")
                ? new[] { "VarietyId", "ProductType" }
                : new[] { field };

            var locks = await _db.FieldLocks
                .Where(l =>
                    l.ResourceName == resource &&
                    fields.Contains(l.FieldName) &&
                    l.IsActive)
                .ToListAsync();

            foreach (var lockItem in locks)
            {
                if (EvaluateConditionString(
                    lockItem.LockCondition, record))
                    return true;
            }

            return false;
        }

        private bool EvaluateConditionString(
            string condition, object record)
        {
            var parts = condition.Split('=', 2);

            if (parts.Length != 2)
                return false;

            var actual = GetPropertyValue(
                record, parts[0].Trim())?.ToString() ?? "";

            return parts[1].Split(',')
                .Select(s => s.Trim())
                .Contains(actual);
        }

        private object? GetPropertyValue(
            object obj, string propertyName)
        {
            var prop = obj.GetType().GetProperty(
                propertyName,
                BindingFlags.Public |
                BindingFlags.Instance |
                BindingFlags.IgnoreCase);

            return prop?.GetValue(obj);
        }
    }
}
