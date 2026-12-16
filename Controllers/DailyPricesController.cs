using FruitBilling.Web.Data;
using FruitBilling.Web.Models;
using FruitBilling.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using static FruitBilling.Web.Services.ExcelImportHelper;

namespace FruitBilling.Web.Controllers
{
    [Authorize(Roles = "Manager,SalesManager,Accountant")]
    public class DailyPricesController : Controller
    {
        private readonly AppDbContext _db;

        public DailyPricesController(AppDbContext db)
        {
            _db = db;
        }

        private async Task LoadLookupsAsync(int? productId)
        {
            ViewBag.Products = (await _db.Products.AsNoTracking().OrderBy(p => p.Name).ToListAsync())
                .Select(p => new SelectListItem(p.Name, p.Id.ToString(), p.Id == productId)).ToList();
            ViewBag.Grades = (await _db.SortingExitPermits.AsNoTracking()
                    .Where(p => !p.IsCancelled && p.Grade != null && p.Grade != "").Select(p => p.Grade!).Distinct().ToListAsync())
                .OrderBy(g => g).ToList();
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? fromDate, string? toDate, int? productId)
        {
            var q = _db.DailyPrices.AsNoTracking().Include(d => d.Product).AsQueryable();
            if (productId.HasValue) q = q.Where(d => d.ProductId == productId.Value);
            if (PersianDateHelper.TryParse(fromDate, out _, out var f)) q = q.Where(d => string.Compare(d.Date, f) >= 0);
            if (PersianDateHelper.TryParse(toDate, out _, out var t)) q = q.Where(d => string.Compare(d.Date, t) <= 0);

            var list = await q.OrderByDescending(d => d.Date).ThenBy(d => d.Product!.Name).Take(500).ToListAsync();

            await LoadLookupsAsync(productId);
            ViewBag.FromDate = fromDate;
            ViewBag.ToDate = toDate;
            ViewBag.Today = PersianDateHelper.Today();
            return View(list);
        }

        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Roles = "Manager,SalesManager")]
        public async Task<IActionResult> Create(string date, int productId, string? grade, decimal pricePerKg, string? note)
        {
            if (!PersianDateHelper.TryParse(date, out _, out var nd))
            {
                TempData["Warning"] = "قالب تاریخ باید مثل 1405/08/27 باشد.";
                return RedirectToAction(nameof(Index));
            }
            if (pricePerKg <= 0)
            {
                TempData["Warning"] = "نرخ باید بیشتر از صفر باشد.";
                return RedirectToAction(nameof(Index));
            }
            if (!await _db.Products.AnyAsync(p => p.Id == productId))
            {
                TempData["Warning"] = "محصول انتخاب‌شده معتبر نیست.";
                return RedirectToAction(nameof(Index));
            }

            var g = string.IsNullOrWhiteSpace(grade) ? null : grade.Trim();
            var sameDay = await _db.DailyPrices.AsNoTracking().Where(d => d.Date == nd && d.ProductId == productId).ToListAsync();
            if (sameDay.Any(d => Norm(d.Grade) == Norm(g)))
            {
                TempData["Warning"] = "برای این تاریخ، محصول و درجه قبلاً نرخ ثبت شده است؛ آن را ویرایش کنید.";
                return RedirectToAction(nameof(Index));
            }

            _db.DailyPrices.Add(new DailyPrice
            {
                Date = nd,
                ProductId = productId,
                Grade = g,
                PricePerKg = pricePerKg,
                Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim()
            });
            await _db.SaveChangesAsync();

            TempData["Msg"] = "نرخ ثبت شد.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [Authorize(Roles = "Manager,SalesManager")]
        public async Task<IActionResult> Edit(int id)
        {
            var d = await _db.DailyPrices.FindAsync(id);
            if (d == null) return NotFound();
            await LoadLookupsAsync(d.ProductId);
            return View(d);
        }

        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Roles = "Manager,SalesManager")]
        public async Task<IActionResult> Edit(int id, string date, int productId, string? grade, decimal pricePerKg, string? note)
        {
            var d = await _db.DailyPrices.FindAsync(id);
            if (d == null) return NotFound();

            if (!PersianDateHelper.TryParse(date, out _, out var nd) || pricePerKg <= 0
                || !await _db.Products.AnyAsync(p => p.Id == productId))
            {
                TempData["Warning"] = "تاریخ، محصول یا نرخ نامعتبر است.";
                return RedirectToAction(nameof(Edit), new { id });
            }

            var g = string.IsNullOrWhiteSpace(grade) ? null : grade.Trim();
            var sameDay = await _db.DailyPrices.AsNoTracking()
                .Where(x => x.Id != id && x.Date == nd && x.ProductId == productId).ToListAsync();
            if (sameDay.Any(x => Norm(x.Grade) == Norm(g)))
            {
                TempData["Warning"] = "برای این تاریخ، محصول و درجه نرخ دیگری وجود دارد.";
                return RedirectToAction(nameof(Edit), new { id });
            }

            d.Date = nd;
            d.ProductId = productId;
            d.Grade = g;
            d.PricePerKg = pricePerKg;
            d.Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
            await _db.SaveChangesAsync();

            TempData["Msg"] = "نرخ ویرایش شد.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Roles = "Manager,SalesManager")]
        public async Task<IActionResult> Delete(int id)
        {
            var d = await _db.DailyPrices.FindAsync(id);
            if (d == null) return NotFound();

            _db.DailyPrices.Remove(d);
            await _db.SaveChangesAsync();
            TempData["Msg"] = "نرخ حذف شد.";
            return RedirectToAction(nameof(Index));
        }
    }
}
