using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FruitBilling.Web.Controllers;
using FruitBilling.Web.Data;
using FruitBilling.Web.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace FruitBilling.Web.Tests;

public class RolesControllerTests
{
    [Fact]
    public async Task SavePermissions_WithCompleteValidList_ShouldSaveAll61Permissions()
    {
        await using var context = await RolesControllerTestContext.CreateAsync();
        var result = await context.Controller.SavePermissions(
            context.Role.Id, BuildValidPermissions());

        Assert.IsType<RedirectToActionResult>(result);

        var saved = await context.Db.RolePermissions
            .Where(p => p.RoleId == context.Role.Id)
            .ToListAsync();

        Assert.Equal(61, saved.Count);
        Assert.Contains(saved, p => p.ResourceName == "ExitPermits" &&
            p.FieldName == "Action_Delete" && p.AccessLevel == "Delete");
        Assert.Contains(saved, p => p.ResourceName == "ExitPermits" &&
            p.FieldName == "Action_Cancel" && p.AccessLevel == "Cancel");
        Assert.Contains(saved, p => p.ResourceName == "ExitPermits" &&
            p.FieldName == "Action_Approve" && p.AccessLevel == "Edit");
    }

    [Fact]
    public async Task SavePermissions_WithIncompleteList_ShouldNotSaveAnything()
    {
        await using var context = await RolesControllerTestContext.CreateAsync();
        var permissions = BuildValidPermissions();
        permissions.RemoveAt(0);

        var result = await context.Controller.SavePermissions(
            context.Role.Id, permissions);

        Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(0, await context.Db.RolePermissions.CountAsync());
    }

    [Fact]
    public async Task SavePermissions_WithInvalidActionAccess_ShouldNotSaveAnything()
    {
        await using var context = await RolesControllerTestContext.CreateAsync();
        var permissions = BuildValidPermissions();

        permissions.Single(p => p.ResourceName == "ExitPermits" &&
            p.FieldName == "Action_Delete").AccessLevel = "Edit";

        var result = await context.Controller.SavePermissions(
            context.Role.Id, permissions);

        Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(0, await context.Db.RolePermissions.CountAsync());
    }

    [Fact]
    public async Task SavePermissions_WhenUpdatingExistingPermission_ShouldPreserveRowConditions()
    {
        await using var context = await RolesControllerTestContext.CreateAsync();

        var existingPermission = new RolePermission
        {
            RoleId = context.Role.Id,
            ResourceName = "ExitPermits",
            FieldName = "Destination",
            AccessLevel = "View",
            RowConditions = new List<RowCondition>
            {
                new RowCondition
                {
                    FieldName = "Destination",
                    Operator = "Equals",
                    Value = "بازار",
                    LogicType = "AND"
                }
            }
        };

        context.Db.RolePermissions.Add(existingPermission);
        await context.Db.SaveChangesAsync();

        var originalPermissionId = existingPermission.Id;
        var originalConditionId = existingPermission.RowConditions.Single().Id;

        var permissions = BuildValidPermissions();
        permissions.Single(p => p.ResourceName == "ExitPermits" &&
            p.FieldName == "Destination").AccessLevel = "Edit";

        var result = await context.Controller.SavePermissions(
            context.Role.Id, permissions);

        Assert.IsType<RedirectToActionResult>(result);

        var updated = await context.Db.RolePermissions
            .AsNoTracking()
            .Include(p => p.RowConditions)
            .SingleAsync(p => p.Id == originalPermissionId);

        Assert.Equal("Edit", updated.AccessLevel);
        var condition = Assert.Single(updated.RowConditions);
        Assert.Equal(originalConditionId, condition.Id);
        Assert.Equal("Destination", condition.FieldName);
        Assert.Equal("Equals", condition.Operator);
        Assert.Equal("بازار", condition.Value);
        Assert.Equal(61, await context.Db.RolePermissions.CountAsync());
    }

    [Fact]
    public async Task SavePermissions_WithDuplicateField_ShouldNotSaveAnything()
    {
        await using var context = await RolesControllerTestContext.CreateAsync();
        var permissions = BuildValidPermissions();

        permissions[1].ResourceName = permissions[0].ResourceName;
        permissions[1].FieldName = permissions[0].FieldName;

        var result = await context.Controller.SavePermissions(
            context.Role.Id, permissions);

        Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(0, await context.Db.RolePermissions.CountAsync());
    }

    [Fact]
    public async Task SavePermissions_WithUnknownField_ShouldNotSaveAnything()
    {
        await using var context = await RolesControllerTestContext.CreateAsync();
        var permissions = BuildValidPermissions();
        permissions[0].FieldName = "UnknownField";

        var result = await context.Controller.SavePermissions(
            context.Role.Id, permissions);

        Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(0, await context.Db.RolePermissions.CountAsync());
    }

    private static List<RolePermissionInput> BuildValidPermissions()
    {
        var fields = new Dictionary<string, string[]>
        {
            ["ExitPermits"] = new[]
            {
                "PermitNumber", "Date", "FarmId", "PlotId",
                "ProductType", "VarietyId", "HarvestMethod",
                "BasketCount", "BasketType", "Destination",
                "VehiclePlate", "DriverName", "ContractorName",
                "Description", "TicketNo_Mزرعه",
                "EmptyWeight_Mزرعه", "GrossWeight_Mزرعه",
                "NetWeight_Mزرعه", "Action_Approve",
                "Action_Delete", "Action_Cancel"
            },
            ["SortingExitPermits"] = new[]
            {
                "PermitNumber", "Date", "BasketCount",
                "ProductType", "VarietyId", "Grade", "FarmName",
                "VehiclePlate", "Destination", "SaleType",
                "Source", "SortingContractor", "MovementType",
                "Description", "TicketNo_Sort",
                "BasketCount_Sort", "EmptyWeight_Sort",
                "GrossWeight_Sort", "Action_Approve",
                "Action_Delete", "Action_Cancel"
            },
            ["Farms"] = new[]
            {
                "Name", "Description", "CoordinatesJson", "AreaHectare"
            },
            ["Plots"] = new[]
            {
                "Name", "CoordinatesJson", "AreaHectare",
                "SectionCount", "SectionGapMeters"
            },
            ["Trees"] = new[]
            {
                "Number", "ProductType", "Latitude",
                "Longitude", "HealthStatus", "Notes"
            },
            ["Roads"] = new[]
            {
                "RoadType", "Name", "CoordinatesJson", "WidthMeters"
            }
        };

        var result = new List<RolePermissionInput>();
        foreach (var resource in fields)
        {
            foreach (var field in resource.Value)
            {
                var access = field switch
                {
                    "Action_Delete" => "Delete",
                    "Action_Cancel" => "Cancel",
                    "Action_Approve" => "Edit",
                    _ => "View"
                };

                result.Add(new RolePermissionInput
                {
                    ResourceName = resource.Key,
                    FieldName = field,
                    AccessLevel = access
                });
            }
        }
        return result;
    }
}

internal sealed class RolesControllerTestContext : IAsyncDisposable
{
    private readonly Microsoft.Data.Sqlite.SqliteConnection _connection;

    public AppDbContext Db { get; }
    public IdentityRole Role { get; }
    public RolesController Controller { get; }

    private RolesControllerTestContext(
        Microsoft.Data.Sqlite.SqliteConnection connection,
        AppDbContext db,
        IdentityRole role,
        RolesController controller)
    {
        _connection = connection;
        Db = db;
        Role = role;
        Controller = controller;
    }

    public static async Task<RolesControllerTestContext> CreateAsync()
    {
        var connection =
            new Microsoft.Data.Sqlite.SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        try
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(connection)
                .Options;
            var db = new AppDbContext(options);
            await db.Database.EnsureCreatedAsync();

            var role = new IdentityRole
            {
                Name = "Manager",
                NormalizedName = "MANAGER"
            };
            db.Roles.Add(role);
            await db.SaveChangesAsync();

            var roleStore = new RoleStore<IdentityRole>(db);
            var roleManager = new RoleManager<IdentityRole>(
                roleStore,
                Array.Empty<IRoleValidator<IdentityRole>>(),
                new UpperInvariantLookupNormalizer(),
                new IdentityErrorDescriber(),
                NullLogger<RoleManager<IdentityRole>>.Instance);

            var controller = new RolesController(roleManager, db);
            var httpContext = new DefaultHttpContext();

            controller.ControllerContext = new ControllerContext
            {
                HttpContext = httpContext
            };
            controller.TempData = new TempDataDictionary(
                httpContext, new TestTempDataProvider());

            return new RolesControllerTestContext(
                connection, db, role, controller);
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await Db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    private sealed class TestTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context)
            => new Dictionary<string, object>();

        public void SaveTempData(
            HttpContext context, IDictionary<string, object> values)
        {
        }
    }
}
