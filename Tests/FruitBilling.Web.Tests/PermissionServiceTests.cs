using FruitBilling.Web.Data;
using FruitBilling.Web.Models;
using FruitBilling.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace FruitBilling.Web.Tests.Services;

public class PermissionServiceTests
{
    [Fact]
    public async Task Manager_ShouldHaveAllAdministrativePermissions()
    {
        await using var context = await PermissionTestContext.CreateAsync("Manager");

        Assert.True(await context.Service.CanApproveAsync(context.User.Id, "ExitPermits"));
        Assert.True(await context.Service.CanDeleteAsync(context.User.Id, "ExitPermits"));
        Assert.True(await context.Service.CanCancelAsync(context.User.Id, "ExitPermits"));
        Assert.True(await context.Service.CanUserImportAsync(context.User.Id, "ExitPermits"));
    }

    [Fact]
    public async Task Delete_ShouldRequireDeletePermission()
    {
        await using var context = await PermissionTestContext.CreateAsync("Accountant");

        await context.AddPermissionAsync("ExitPermits", "Action_Delete", "View");

        Assert.False(
            await context.Service.CanDeleteAsync(context.User.Id, "ExitPermits"));

        await context.SetPermissionAsync("ExitPermits", "Action_Delete", "Delete");

        Assert.True(
            await context.Service.CanDeleteAsync(context.User.Id, "ExitPermits"));
    }

    [Fact]
    public async Task Cancel_ShouldRequireCancelPermission()
    {
        await using var context = await PermissionTestContext.CreateAsync("Accountant");

        await context.AddPermissionAsync("ExitPermits", "Action_Cancel", "None");

        Assert.False(
            await context.Service.CanCancelAsync(context.User.Id, "ExitPermits"));

        await context.SetPermissionAsync("ExitPermits", "Action_Cancel", "Cancel");

        Assert.True(
            await context.Service.CanCancelAsync(context.User.Id, "ExitPermits"));
    }

    [Fact]
    public async Task Approve_ShouldRequireEditPermission()
    {
        await using var context = await PermissionTestContext.CreateAsync("Accountant");

        await context.AddPermissionAsync("ExitPermits", "Action_Approve", "View");

        Assert.False(
            await context.Service.CanApproveAsync(context.User.Id, "ExitPermits"));

        await context.SetPermissionAsync("ExitPermits", "Action_Approve", "Edit");

        Assert.True(
            await context.Service.CanApproveAsync(context.User.Id, "ExitPermits"));
    }

    [Fact]
    public async Task Approve_ShouldRespectRowConditions()
    {
        await using var context = await PermissionTestContext.CreateAsync("Accountant");

        var permission = await context.AddPermissionAsync(
            "ExitPermits", "Action_Approve", "Edit");

        context.Db.RowConditions.Add(new RowCondition
        {
            RolePermissionId = permission.Id,
            FieldName = "Status",
            Operator = "Equals",
            Value = "Open",
            LogicType = "AND"
        });

        await context.Db.SaveChangesAsync();

        Assert.True(await context.Service.CanApproveAsync(
            context.User.Id,
            "ExitPermits",
            new TestRecord { Status = "Open" }));

        Assert.False(await context.Service.CanApproveAsync(
            context.User.Id,
            "ExitPermits",
            new TestRecord { Status = "Closed" }));
    }

    [Fact]
    public async Task Approve_ShouldRespectActiveFieldLocks()
    {
        await using var context = await PermissionTestContext.CreateAsync("Accountant");

        await context.AddPermissionAsync(
            "ExitPermits", "Action_Approve", "Edit");

        context.Db.FieldLocks.Add(new FieldLock
        {
            ResourceName = "ExitPermits",
            FieldName = "Action_Approve",
            LockCondition = "Status=Confirmed",
            IsActive = true
        });

        await context.Db.SaveChangesAsync();

        Assert.True(await context.Service.CanApproveAsync(
            context.User.Id,
            "ExitPermits",
            new TestRecord { Status = "Open" }));

        Assert.False(await context.Service.CanApproveAsync(
            context.User.Id,
            "ExitPermits",
            new TestRecord { Status = "Confirmed" }));
    }

    [Fact]
    public async Task Manager_ShouldRespectApprovalRowConditions()
    {
        await using var context = await PermissionTestContext.CreateAsync("Manager");

        var permission = await context.AddPermissionAsync(
            "ExitPermits", "Action_Approve", "Edit");

        context.Db.RowConditions.Add(new RowCondition
        {
            RolePermissionId = permission.Id,
            FieldName = "Status",
            Operator = "Equals",
            Value = "Open",
            LogicType = "AND"
        });

        await context.Db.SaveChangesAsync();

        Assert.True(await context.Service.CanApproveAsync(
            context.User.Id,
            "ExitPermits",
            new TestRecord { Status = "Open" }));

        Assert.False(await context.Service.CanApproveAsync(
            context.User.Id,
            "ExitPermits",
            new TestRecord { Status = "Closed" }));
    }

    [Fact]
    public async Task Manager_ShouldRespectActiveApprovalFieldLocks()
    {
        await using var context = await PermissionTestContext.CreateAsync("Manager");

        context.Db.FieldLocks.Add(new FieldLock
        {
            ResourceName = "ExitPermits",
            FieldName = "Action_Approve",
            LockCondition = "Status=Confirmed",
            IsActive = true
        });

        await context.Db.SaveChangesAsync();

        Assert.True(await context.Service.CanApproveAsync(
            context.User.Id,
            "ExitPermits",
            new TestRecord { Status = "Open" }));

        Assert.False(await context.Service.CanApproveAsync(
            context.User.Id,
            "ExitPermits",
            new TestRecord { Status = "Confirmed" }));
    }

    [Fact]
    public async Task MultipleRoles_ShouldApplyApprovalRowConditionsFromEveryRole()
    {
        await using var context = await PermissionTestContext.CreateAsync("Accountant");

        var firstPermission = await context.AddPermissionAsync(
            "ExitPermits", "Action_Approve", "Edit");

        context.Db.RowConditions.Add(new RowCondition
        {
            RolePermissionId = firstPermission.Id,
            FieldName = "Status",
            Operator = "Equals",
            Value = "Open",
            LogicType = "AND"
        });

        var secondRole = await context.AddRoleAsync("SalesManager");

        var secondPermission = await context.AddPermissionForRoleAsync(
            secondRole.Id, "ExitPermits", "Action_Approve", "Edit");

        context.Db.RowConditions.Add(new RowCondition
        {
            RolePermissionId = secondPermission.Id,
            FieldName = "Status",
            Operator = "Equals",
            Value = "Closed",
            LogicType = "AND"
        });

        await context.Db.SaveChangesAsync();

        Assert.False(await context.Service.CanApproveAsync(
            context.User.Id,
            "ExitPermits",
            new TestRecord { Status = "Open" }));

        Assert.False(await context.Service.CanApproveAsync(
            context.User.Id,
            "ExitPermits",
            new TestRecord { Status = "Closed" }));
    }
    [Fact]
    public async Task ViewField_ShouldRespectRowConditions()
    {
        await using var context = await PermissionTestContext.CreateAsync("Accountant");

        var permission = await context.AddPermissionAsync(
            "ExitPermits", "Destination", "View");

        context.Db.RowConditions.Add(new RowCondition
        {
            RolePermissionId = permission.Id,
            FieldName = "Status",
            Operator = "Equals",
            Value = "Open",
            LogicType = "AND"
        });

        await context.Db.SaveChangesAsync();

        var allowedRecord = new TestRecord { Status = "Open" };
        var deniedRecord = new TestRecord { Status = "Closed" };

        Assert.True(await context.Service.CanViewFieldAsync(
            context.User.Id, "ExitPermits", "Destination", allowedRecord));

        Assert.False(await context.Service.CanViewFieldAsync(
            context.User.Id, "ExitPermits", "Destination", deniedRecord));
    }

    [Fact]
    public async Task EditField_ShouldRespectActiveFieldLocks()
    {
        await using var context = await PermissionTestContext.CreateAsync("Accountant");

        await context.AddPermissionAsync("ExitPermits", "Destination", "Edit");

        context.Db.FieldLocks.Add(new FieldLock
        {
            ResourceName = "ExitPermits",
            FieldName = "Destination",
            LockCondition = "Status=Confirmed",
            IsActive = true
        });

        await context.Db.SaveChangesAsync();

        var editableRecord = new TestRecord { Status = "Open" };
        var lockedRecord = new TestRecord { Status = "Confirmed" };

        Assert.True(await context.Service.CanEditFieldAsync(
            context.User.Id, "ExitPermits", "Destination", editableRecord));

        Assert.False(await context.Service.CanEditFieldAsync(
            context.User.Id, "ExitPermits", "Destination", lockedRecord));
    }

    [Fact]
    public async Task EditField_ShouldIgnoreInactiveFieldLocks()
    {
        await using var context = await PermissionTestContext.CreateAsync("Accountant");

        await context.AddPermissionAsync("ExitPermits", "Destination", "Edit");

        context.Db.FieldLocks.Add(new FieldLock
        {
            ResourceName = "ExitPermits",
            FieldName = "Destination",
            LockCondition = "Status=Confirmed",
            IsActive = false
        });

        await context.Db.SaveChangesAsync();

        var record = new TestRecord { Status = "Confirmed" };

        Assert.True(await context.Service.CanEditFieldAsync(
            context.User.Id, "ExitPermits", "Destination", record));
    }

    [Fact]
    public async Task VarietyId_ShouldFallbackToProductTypePermission()
    {
        await using var context = await PermissionTestContext.CreateAsync("Accountant");

        await context.AddPermissionAsync("ExitPermits", "ProductType", "Edit");

        Assert.True(await context.Service.CanEditFieldAsync(
            context.User.Id, "ExitPermits", "VarietyId"));
    }

    [Fact]
    public async Task VarietyId_ShouldUseItsOwnPermissionWhenDefined()
    {
        await using var context = await PermissionTestContext.CreateAsync("Accountant");

        await context.AddPermissionAsync("ExitPermits", "ProductType", "Edit");
        await context.AddPermissionAsync("ExitPermits", "VarietyId", "View");

        Assert.False(await context.Service.CanEditFieldAsync(
            context.User.Id, "ExitPermits", "VarietyId"));

        Assert.True(await context.Service.CanViewFieldAsync(
            context.User.Id, "ExitPermits", "VarietyId"));
    }

    [Fact]
    public async Task Import_ShouldRequireUserSpecificPermission()
    {
        await using var context = await PermissionTestContext.CreateAsync("Accountant");

        Assert.False(await context.Service.CanUserImportAsync(
            context.User.Id, "ExitPermits"));

        context.Db.UserImportPermissions.Add(new UserImportPermission
        {
            UserId = context.User.Id,
            ResourceName = "ExitPermits",
            CanImport = true
        });

        await context.Db.SaveChangesAsync();

        Assert.True(await context.Service.CanUserImportAsync(
            context.User.Id, "ExitPermits"));

        Assert.False(await context.Service.CanUserImportAsync(
            context.User.Id, "SortingExitPermits"));
    }

    [Fact]
    public async Task InvalidUser_ShouldNotHaveDeleteCancelOrImportPermission()
    {
        await using var context = await PermissionTestContext.CreateAsync("Accountant");

        Assert.False(await context.Service.CanDeleteAsync(
            "", "ExitPermits"));

        Assert.False(await context.Service.CanDeleteAsync(
            "non-existent-user", "ExitPermits"));

        Assert.False(await context.Service.CanCancelAsync(
            "", "ExitPermits"));

        Assert.False(await context.Service.CanCancelAsync(
            "non-existent-user", "ExitPermits"));

        Assert.False(await context.Service.CanUserImportAsync(
            "", "ExitPermits"));

        Assert.False(await context.Service.CanUserImportAsync(
            "non-existent-user", "ExitPermits"));
    }

    [Fact]
    public async Task EditField_ShouldValidateNewValueAgainstRowConditions()
    {
        await using var context = await PermissionTestContext.CreateAsync("Accountant");

        var permission = await context.AddPermissionAsync(
            "ExitPermits", "Status", "Edit");

        context.Db.RowConditions.Add(new RowCondition
        {
            RolePermissionId = permission.Id,
            FieldName = "Status",
            Operator = "Equals",
            Value = "Open",
            LogicType = "AND"
        });

        await context.Db.SaveChangesAsync();

        var record = new TestRecord { Status = "Open" };

        Assert.True(await context.Service.CanEditFieldAsync(
            context.User.Id,
            "ExitPermits",
            "Status",
            record,
            "Open"));

        Assert.False(await context.Service.CanEditFieldAsync(
            context.User.Id,
            "ExitPermits",
            "Status",
            record,
            "Closed"));
    }

    [Fact]
    public async Task MultipleRoles_ShouldCombineViewAndEditPermissions()
    {
        await using var context = await PermissionTestContext.CreateAsync("Accountant");

        await context.AddPermissionAsync("ExitPermits", "Destination", "View");

        var secondRole = await context.AddRoleAsync("SalesManager");

        await context.AddPermissionForRoleAsync(
            secondRole.Id, "ExitPermits", "Destination", "Edit");

        Assert.True(await context.Service.CanViewFieldAsync(
            context.User.Id, "ExitPermits", "Destination"));

        Assert.True(await context.Service.CanEditFieldAsync(
            context.User.Id, "ExitPermits", "Destination"));
    }

    [Fact]
    public async Task MultipleRoles_ShouldApplyRowConditionsFromEveryRole()
    {
        await using var context = await PermissionTestContext.CreateAsync("Accountant");

        var firstPermission = await context.AddPermissionAsync(
            "ExitPermits", "Destination", "Edit");

        context.Db.RowConditions.Add(new RowCondition
        {
            RolePermissionId = firstPermission.Id,
            FieldName = "Status",
            Operator = "Equals",
            Value = "Open",
            LogicType = "AND"
        });

        var secondRole = await context.AddRoleAsync("SalesManager");

        var secondPermission = await context.AddPermissionForRoleAsync(
            secondRole.Id, "ExitPermits", "Destination", "None");

        context.Db.RowConditions.Add(new RowCondition
        {
            RolePermissionId = secondPermission.Id,
            FieldName = "Status",
            Operator = "Equals",
            Value = "Closed",
            LogicType = "AND"
        });

        await context.Db.SaveChangesAsync();

        var record = new TestRecord { Status = "Open" };

        Assert.False(await context.Service.CanEditFieldAsync(
            context.User.Id, "ExitPermits", "Destination", record));
    }

    [Fact]
    public async Task VarietyId_ShouldRespectLegacyProductTypeRowConditions()
    {
        await using var context = await PermissionTestContext.CreateAsync("Accountant");

        var legacyPermission = await context.AddPermissionAsync(
            "ExitPermits", "ProductType", "View");

        context.Db.RowConditions.Add(new RowCondition
        {
            RolePermissionId = legacyPermission.Id,
            FieldName = "Status",
            Operator = "Equals",
            Value = "Open",
            LogicType = "AND"
        });

        await context.AddPermissionAsync(
            "ExitPermits", "VarietyId", "View");

        await context.Db.SaveChangesAsync();

        var allowedRecord = new TestRecord { Status = "Open" };
        var deniedRecord = new TestRecord { Status = "Closed" };

        Assert.True(await context.Service.CanViewFieldAsync(
            context.User.Id, "ExitPermits", "VarietyId", allowedRecord));

        Assert.False(await context.Service.CanViewFieldAsync(
            context.User.Id, "ExitPermits", "VarietyId", deniedRecord));
    }

    [Fact]
    public async Task VarietyId_ShouldRespectLegacyProductTypeFieldLocks()
    {
        await using var context = await PermissionTestContext.CreateAsync("Accountant");

        await context.AddPermissionAsync(
            "ExitPermits", "VarietyId", "Edit");

        context.Db.FieldLocks.Add(new FieldLock
        {
            ResourceName = "ExitPermits",
            FieldName = "ProductType",
            LockCondition = "Status=Confirmed",
            IsActive = true
        });

        await context.Db.SaveChangesAsync();

        var editableRecord = new TestRecord { Status = "Open" };
        var lockedRecord = new TestRecord { Status = "Confirmed" };

        Assert.True(await context.Service.CanEditFieldAsync(
            context.User.Id, "ExitPermits", "VarietyId", editableRecord));

        Assert.False(await context.Service.CanEditFieldAsync(
            context.User.Id, "ExitPermits", "VarietyId", lockedRecord));
    }

    [Fact]
    public async Task MultipleRoles_ShouldAllowDeleteWhenOneRoleGrantsIt()
    {
        await using var context = await PermissionTestContext.CreateAsync("Accountant");

        await context.AddPermissionAsync(
            "ExitPermits", "Action_Delete", "None");

        var secondRole = await context.AddRoleAsync("SalesManager");

        await context.AddPermissionForRoleAsync(
            secondRole.Id, "ExitPermits", "Action_Delete", "Delete");

        Assert.True(await context.Service.CanDeleteAsync(
            context.User.Id, "ExitPermits"));
    }
    public class TestRecord
    {
        public string Status { get; set; } = "";
    }
}

internal sealed class PermissionTestContext : IAsyncDisposable
{
    private readonly SqliteConnection _connection;

    public AppDbContext Db { get; }
    public UserManager<IdentityUser> UserManager { get; }
    public PermissionService Service { get; }
    public IdentityUser User { get; }
    public IdentityRole Role { get; }

    private PermissionTestContext(
        SqliteConnection connection,
        AppDbContext db,
        UserManager<IdentityUser> userManager,
        IdentityUser user,
        IdentityRole role)
    {
        _connection = connection;
        Db = db;
        UserManager = userManager;
        User = user;
        Role = role;
        Service = new PermissionService(db, userManager);
    }

    public static async Task<PermissionTestContext> CreateAsync(string roleName)
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        try
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(connection)
                .Options;

            var db = new AppDbContext(options);

            await db.Database.EnsureCreatedAsync();

            var userStore = new UserStore<IdentityUser>(db);

            var userManager = new UserManager<IdentityUser>(
                userStore,
                Options.Create(new IdentityOptions()),
                new PasswordHasher<IdentityUser>(),
                new IUserValidator<IdentityUser>[]
                {
                    new UserValidator<IdentityUser>()
                },
                new IPasswordValidator<IdentityUser>[]
                {
                    new PasswordValidator<IdentityUser>()
                },
                new UpperInvariantLookupNormalizer(),
                new IdentityErrorDescriber(),
                null!,
                NullLogger<UserManager<IdentityUser>>.Instance);

            var role = new IdentityRole
            {
                Name = roleName,
                NormalizedName = roleName.ToUpperInvariant()
            };

            db.Roles.Add(role);
            await db.SaveChangesAsync();

            var user = new IdentityUser
            {
                UserName = "permission-test-user",
                Email = "permission-test@example.com"
            };

            var createResult = await userManager.CreateAsync(user, "TestPassword123!");

            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Could not create test user: " +
                    string.Join("; ", createResult.Errors.Select(e => e.Description)));
            }

            var roleResult = await userManager.AddToRoleAsync(user, roleName);

            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Could not assign test role: " +
                    string.Join("; ", roleResult.Errors.Select(e => e.Description)));
            }

            return new PermissionTestContext(
                connection, db, userManager, user, role);
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    public async Task<RolePermission> AddPermissionAsync(
        string resource,
        string field,
        string access)
    {
        var permission = new RolePermission
        {
            RoleId = Role.Id,
            ResourceName = resource,
            FieldName = field,
            AccessLevel = access
        };

        Db.RolePermissions.Add(permission);
        await Db.SaveChangesAsync();

        return permission;
    }

    public async Task SetPermissionAsync(
        string resource,
        string field,
        string access)
    {
        var permission = await Db.RolePermissions.FirstOrDefaultAsync(p =>
            p.RoleId == Role.Id &&
            p.ResourceName == resource &&
            p.FieldName == field);

        if (permission == null)
        {
            await AddPermissionAsync(resource, field, access);
            return;
        }

        permission.AccessLevel = access;
        await Db.SaveChangesAsync();
    }

    public async Task<IdentityRole> AddRoleAsync(string roleName)
    {
        var role = new IdentityRole
        {
            Name = roleName,
            NormalizedName = roleName.ToUpperInvariant()
        };

        Db.Roles.Add(role);
        await Db.SaveChangesAsync();

        var result = await UserManager.AddToRoleAsync(User, roleName);

        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                "Could not assign additional test role: " +
                string.Join("; ", result.Errors.Select(e => e.Description)));
        }

        return role;
    }

    public async Task<RolePermission> AddPermissionForRoleAsync(
        string roleId,
        string resource,
        string field,
        string access)
    {
        var permission = new RolePermission
        {
            RoleId = roleId,
            ResourceName = resource,
            FieldName = field,
            AccessLevel = access
        };

        Db.RolePermissions.Add(permission);
        await Db.SaveChangesAsync();

        return permission;
    }
    public async ValueTask DisposeAsync()
    {
        await Db.DisposeAsync();
        await _connection.DisposeAsync();
    }
}
