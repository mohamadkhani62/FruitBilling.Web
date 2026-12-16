using System.Globalization;
using FruitBilling.Web.Data;
using FruitBilling.Web.Models;
using FruitBilling.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FruitBilling.Web.Controllers
{
    [Authorize(Roles = "Manager")]
    public class SettlementSettingsController : Controller
    {
        private readonly AppDbContext _db;

        public SettlementSettingsController(AppDbContext db)
        {
            _db = db;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var (delay, commission) = await SettlementSettings.LoadAsync(_db);
            var products = await _db.Products.AsNoTracking().OrderBy(p => p.Name).ToListAsync();

            var vm = new SettingsVm
            {
                MaxPaymentDelayDays = delay,
                MaxCommissionPercent = commission,
                Products = products.Select(p => new ProductLimitVm
                {
                    Id = p.Id,
                    Name = p.Name,
                    AllowedLossPercent = p.AllowedLossPercent,
                    MaxCommissionPercent = p.MaxCommissionPercent
                }).ToList()
            };
            return View(vm);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(SettingsVm vm)
        {
            bool Bad(decimal? v) => v.HasValue && (v.Value < 0 || v.Value > 100);

            if ((vm.MaxPaymentDelayDays.HasValue && vm.MaxPaymentDelayDays.Value < 0)
                || Bad(vm.MaxCommissionPercent)
                || vm.Products.Any(p => Bad(p.AllowedLossPercent) || Bad(p.MaxCommissionPercent)))
            {
                TempData["Warning"] = "درصدها باید بین ۰ و ۱۰۰ و تعداد روز نمی‌تواند منفی باشد.";
                return RedirectToAction(nameof(Index));
            }

            await UpsertAsync(SettlementSettings.MaxPaymentDelayDays,
                vm.MaxPaymentDelayDays?.ToString(CultureInfo.InvariantCulture));
            await UpsertAsync(SettlementSettings.MaxCommissionPercent,
                vm.MaxCommissionPercent?.ToString(CultureInfo.InvariantCulture));

            var ids = vm.Products.Select(p => p.Id).ToList();
            var products = await _db.Products.Where(p => ids.Contains(p.Id)).ToListAsync();
            foreach (var pv in vm.Products)
            {
                var p = products.FirstOrDefault(x => x.Id == pv.Id);
                if (p == null) continue;
                p.AllowedLossPercent = pv.AllowedLossPercent;
                p.MaxCommissionPercent = pv.MaxCommissionPercent;
            }

            await _db.SaveChangesAsync();
            TempData["Msg"] = "تنظیمات ذخیره شد.";
            return RedirectToAction(nameof(Index));
        }

        private async Task UpsertAsync(string key, string? value)
        {
            var row = await _db.AppSettings.FirstOrDefaultAsync(x => x.Key == key);
            if (string.IsNullOrWhiteSpace(value))
            {
                if (row != null) _db.AppSettings.Remove(row);
                return;
            }

            if (row == null) _db.AppSettings.Add(new AppSetting { Key = key, Value = value });
            else row.Value = value;
        }
    }
}
