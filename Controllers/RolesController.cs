using FruitBilling.Web.Data;
using FruitBilling.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace FruitBilling.Web.Controllers
{
    [Authorize(Roles = "Manager")]
    public class RolesController : Controller
    {
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly AppDbContext _db;

        public RolesController(RoleManager<IdentityRole> roleManager, AppDbContext db)
        {
            _roleManager = roleManager;
            _db = db;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var roles = await _roleManager.Roles.ToListAsync();
            return View(roles);
        }

        [HttpGet]
        public async Task<IActionResult> Permissions(string roleId)
        {
            var role = await _roleManager.FindByIdAsync(roleId);
            if (role == null) return NotFound();

            ViewBag.RoleId = roleId;
            ViewBag.RoleName = role.Name;

            var resources = new List<string> {
                "ExitPermits", "SortingExitPermits", "Farms", "Plots", "Trees", "Roads"
            };
            ViewBag.Resources = resources;

            var permissions = await _db.RolePermissions
                .Include(p => p.RowConditions)
                .Where(p => p.RoleId == roleId)
                .ToListAsync();

            ViewBag.Permissions = permissions;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
                public async Task<IActionResult> SavePermissions(string roleId, List<RolePermissionInput> permissions)
        {
            if (string.IsNullOrWhiteSpace(roleId))
                return BadRequest();

            var role = await _roleManager.FindByIdAsync(roleId);
            if (role == null)
                return NotFound();

            if (permissions == null)
            {
                TempData["Msg"] = "اطلاعات مجوزها ارسال نشده است.";
                return RedirectToAction(nameof(Permissions), new { roleId });
            }

            var expectedFields = new Dictionary<string, string[]>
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

            var expectedCount = expectedFields.Values.Sum(x => x.Length);

            if (permissions.Count != expectedCount)
            {
                TempData["Msg"] = "اطلاعات مجوزها ناقص است؛ هیچ تغییری ذخیره نشد.";
                return RedirectToAction(nameof(Permissions), new { roleId });
            }

            var submittedKeys = new HashSet<string>();

            foreach (var p in permissions)
            {
                if (p == null ||
                    string.IsNullOrWhiteSpace(p.ResourceName) ||
                    string.IsNullOrWhiteSpace(p.FieldName))
                {
                    TempData["Msg"] = "اطلاعات یکی از مجوزها ناقص است.";
                    return RedirectToAction(nameof(Permissions), new { roleId });
                }

                if (!expectedFields.TryGetValue(p.ResourceName, out var fields) ||
                    !fields.Contains(p.FieldName))
                {
                    TempData["Msg"] = "منبع یا فیلد نامعتبر است.";
                    return RedirectToAction(nameof(Permissions), new { roleId });
                }

                var key = p.ResourceName + "\u001f" + p.FieldName;

                if (!submittedKeys.Add(key))
                {
                    TempData["Msg"] = "فیلد تکراری در فرم وجود دارد.";
                    return RedirectToAction(nameof(Permissions), new { roleId });
                }

                var validAccess = p.FieldName switch
                {
                    "Action_Delete" =>
                        p.AccessLevel == "Delete" || p.AccessLevel == "None",

                    "Action_Cancel" =>
                        p.AccessLevel == "Cancel" || p.AccessLevel == "None",

                    "Action_Approve" =>
                        p.AccessLevel == "Edit" || p.AccessLevel == "None",

                    _ =>
                        p.AccessLevel == "View" ||
                        p.AccessLevel == "Edit" ||
                        p.AccessLevel == "None"
                };

                if (!validAccess)
                {
                    TempData["Msg"] = "سطح دسترسی ارسالی نامعتبر است.";
                    return RedirectToAction(nameof(Permissions), new { roleId });
                }
            }

            if (submittedKeys.Count != expectedCount)
            {
                TempData["Msg"] = "تمام فیلدهای مجوز ارسال نشده‌اند.";
                return RedirectToAction(nameof(Permissions), new { roleId });
            }

            var existing = await _db.RolePermissions
                .Where(p => p.RoleId == roleId)
                .Include(p => p.RowConditions)
                .ToListAsync();

            foreach (var p in permissions)
            {
                var permission = existing.FirstOrDefault(x =>
                    x.ResourceName == p.ResourceName &&
                    x.FieldName == p.FieldName);

                if (permission == null)
                {
                    permission = new RolePermission
                    {
                        RoleId = roleId,
                        ResourceName = p.ResourceName,
                        FieldName = p.FieldName
                    };

                    _db.RolePermissions.Add(permission);
                    existing.Add(permission);
                }

                permission.AccessLevel = p.AccessLevel;
            }

            await _db.SaveChangesAsync();

            TempData["Msg"] = "دسترسی‌ها با موفقیت ذخیره شد.";
            return RedirectToAction(nameof(Permissions), new { roleId });
        }
    }

    public class RolePermissionInput
    {
        public string ResourceName { get; set; } = "";
        public string FieldName { get; set; } = "";
        public string AccessLevel { get; set; } = "None";
    }
}