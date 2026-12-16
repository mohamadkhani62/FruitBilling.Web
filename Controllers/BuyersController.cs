using FruitBilling.Web.Data;
using FruitBilling.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static FruitBilling.Web.Services.ExcelImportHelper;

namespace FruitBilling.Web.Controllers
{
    [Authorize(Roles = "Manager,SalesManager,Accountant")]
    public class BuyersController : Controller
    {
        private readonly AppDbContext _db;

        public BuyersController(AppDbContext db)
        {
            _db = db;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var list = await _db.Buyers.AsNoTracking().OrderBy(b => b.Name).ThenBy(b => b.City).ToListAsync();
            return View(list);
        }

        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Roles = "Manager,SalesManager")]
        public async Task<IActionResult> Create(string name, string? city, decimal? defaultCommissionPercent, string? phone)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                TempData["Warning"] = "نام بارفروش الزامی است.";
                return RedirectToAction(nameof(Index));
            }
            if (defaultCommissionPercent.HasValue && (defaultCommissionPercent < 0 || defaultCommissionPercent > 100))
            {
                TempData["Warning"] = "درصد کمیسیون باید بین ۰ و ۱۰۰ باشد.";
                return RedirectToAction(nameof(Index));
            }

            var key = Norm(name) + "|" + Norm(city);
            var existing = await _db.Buyers.AsNoTracking().ToListAsync();
            if (existing.Any(b => Norm(b.Name) + "|" + Norm(b.City) == key))
            {
                TempData["Warning"] = "این بارفروش (با همین شهر) قبلاً ثبت شده است.";
                return RedirectToAction(nameof(Index));
            }

            _db.Buyers.Add(new Buyer
            {
                Name = name.Trim(),
                City = string.IsNullOrWhiteSpace(city) ? null : city.Trim(),
                DefaultCommissionPercent = defaultCommissionPercent,
                Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim()
            });
            await _db.SaveChangesAsync();

            TempData["Msg"] = "بارفروش ثبت شد.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [Authorize(Roles = "Manager,SalesManager")]
        public async Task<IActionResult> Edit(int id)
        {
            var b = await _db.Buyers.FindAsync(id);
            if (b == null) return NotFound();
            return View(b);
        }

        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Roles = "Manager,SalesManager")]
        public async Task<IActionResult> Edit(int id, string name, string? city, decimal? defaultCommissionPercent, string? phone)
        {
            var b = await _db.Buyers.FindAsync(id);
            if (b == null) return NotFound();

            if (string.IsNullOrWhiteSpace(name))
            {
                TempData["Warning"] = "نام بارفروش الزامی است.";
                return RedirectToAction(nameof(Edit), new { id });
            }
            if (defaultCommissionPercent.HasValue && (defaultCommissionPercent < 0 || defaultCommissionPercent > 100))
            {
                TempData["Warning"] = "درصد کمیسیون باید بین ۰ و ۱۰۰ باشد.";
                return RedirectToAction(nameof(Edit), new { id });
            }

            b.Name = name.Trim();
            b.City = string.IsNullOrWhiteSpace(city) ? null : city.Trim();
            b.DefaultCommissionPercent = defaultCommissionPercent;
            b.Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
            await _db.SaveChangesAsync();

            TempData["Msg"] = "بارفروش ویرایش شد.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Roles = "Manager")]
        public async Task<IActionResult> Delete(int id)
        {
            var b = await _db.Buyers.FindAsync(id);
            if (b == null) return NotFound();

            if (await _db.SalesSettlements.AnyAsync(s => s.BuyerId == id))
            {
                TempData["Warning"] = "این بارفروش در صافی‌ها استفاده شده و قابل حذف نیست.";
                return RedirectToAction(nameof(Index));
            }

            _db.Buyers.Remove(b);
            await _db.SaveChangesAsync();
            TempData["Msg"] = "بارفروش حذف شد.";
            return RedirectToAction(nameof(Index));
        }
    }
}
