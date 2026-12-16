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
    // مشاهده: مدیر، مدیر فروش، حسابدار؛ ثبت و ویرایش: مدیر و مدیر فروش؛ تأیید واریزی: حسابدار و مدیر
    [Authorize(Roles = "Manager,SalesManager,Accountant")]
    public class SettlementsController : Controller
    {
        private readonly AppDbContext _db;

        public SettlementsController(AppDbContext db)
        {
            _db = db;
        }

        private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

        private static string? NormDate(string? input, string label, List<string> errors)
        {
            if (string.IsNullOrWhiteSpace(input)) return null;
            if (PersianDateHelper.TryParse(input, out _, out var n)) return n;
            errors.Add($"{label}: قالب تاریخ باید مثل 1405/08/27 باشد.");
            return null;
        }

        private static bool IsSettleType(string? saleType)
        {
            var t = SortingMovement.CanonicalSaleType(saleType);
            return t == SortingMovement.Cash || t == SortingMovement.Market || t == SortingMovement.Gift;
        }

        // نرخ روز: همان تاریخ و محصول (و درجه اگر نرخ مخصوص داشته باشد)
        private async Task<decimal> LookupPriceAsync(SortingExitPermit p, List<Product> products)
        {
            if (string.IsNullOrWhiteSpace(p.Date)) return 0m;

            int? productId = p.ProductId;
            if (!productId.HasValue)
            {
                var key = Norm(p.ProductType);
                productId = key.Length == 0 ? null : products.FirstOrDefault(x => Norm(x.Name) == key)?.Id;
            }
            if (!productId.HasValue) return 0m;

            var date = PersianDateHelper.TryParse(p.Date, out _, out var nd) ? nd : p.Date!;
            var prices = await _db.DailyPrices.AsNoTracking()
                .Where(d => d.ProductId == productId.Value && d.Date == date)
                .ToListAsync();

            var g = Norm(p.Grade);
            var exact = g.Length > 0 ? prices.FirstOrDefault(d => Norm(d.Grade) == g) : null;
            var general = prices.FirstOrDefault(d => string.IsNullOrWhiteSpace(d.Grade));
            return (exact ?? general)?.PricePerKg ?? 0m;
        }

        // ------------------------------------------------------------
        // لیست
        // ------------------------------------------------------------
        [HttpGet]
        public async Task<IActionResult> Index(int? cycleId, string? saleType, string? pay, int? buyerId, int? focusId)
        {
            var cycles = await _db.HarvestCycles.AsNoTracking()
                .OrderByDescending(c => c.Year).ThenBy(c => c.Name).ToListAsync();
            int cid = cycleId ?? (cycles.FirstOrDefault()?.Id ?? 0);

            var q = _db.SalesSettlements.AsNoTracking()
                .Include(s => s.Buyer)
                .Include(s => s.Lines).ThenInclude(l => l.Permit)
                .AsQueryable();
            if (cid != 0) q = q.Where(s => s.HarvestCycleId == cid);
            if (!string.IsNullOrWhiteSpace(saleType)) q = q.Where(s => s.SaleType == saleType);
            if (buyerId.HasValue) q = q.Where(s => s.BuyerId == buyerId.Value);

            var list = await q.OrderBy(s => s.ExitDate).ThenBy(s => s.Id).ToListAsync();
            if (!string.IsNullOrWhiteSpace(pay))
                list = list.Where(s => SettlementCalculator.PayState(s) == pay).ToList();

            var products = await _db.Products.AsNoTracking().ToListAsync();
            var (maxDelay, maxComm) = await SettlementSettings.LoadAsync(_db);
            var warnings = list.ToDictionary(s => s.Id, s => SettlementCalculator.Check(s, products, maxDelay, maxComm));

            var cycleItems = new List<SelectListItem> { new SelectListItem("همه‌ی دوره‌ها", "0", cid == 0) };
            cycleItems.AddRange(cycles.Select(c => new SelectListItem(c.Name, c.Id.ToString(), c.Id == cid)));

            ViewBag.CycleItems = cycleItems;
            ViewBag.CycleId = cid;
            ViewBag.SaleType = saleType;
            ViewBag.Pay = pay;
            ViewBag.BuyerId = buyerId;
            ViewBag.Buyers = await _db.Buyers.AsNoTracking().OrderBy(b => b.Name).ToListAsync();
            ViewBag.Warnings = warnings;
            ViewBag.FocusId = focusId ?? list.LastOrDefault()?.Id;

            return View(list);
        }

        // ------------------------------------------------------------
        // ثبت صافی جدید: انتخاب برگه‌های سورتینگ
        // ------------------------------------------------------------
        [HttpGet]
        [Authorize(Roles = "Manager,SalesManager")]
        public async Task<IActionResult> Create(int? cycleId, string? plate)
        {
            var cycles = await _db.HarvestCycles.AsNoTracking()
                .OrderByDescending(c => c.Year).ThenBy(c => c.Name).ToListAsync();
            int cid = cycleId ?? (cycles.FirstOrDefault()?.Id ?? 0);

            var used = (await _db.SettlementLines.AsNoTracking().Select(l => l.SortingExitPermitId).ToListAsync()).ToHashSet();

            var permits = await _db.SortingExitPermits.AsNoTracking()
                .Where(p => !p.IsCancelled && (cid == 0 || p.HarvestCycleId == cid) && p.BasculTickets.Any())
                .Select(p => new EligiblePermitVm
                {
                    Id = p.Id,
                    Date = p.Date,
                    Number = p.PermitNumber,
                    Product = p.Product != null ? p.Product.Name : p.ProductType,
                    Grade = p.Grade,
                    Plate = p.VehiclePlate,
                    Destination = p.Destination,
                    SaleType = p.SaleType,
                    Status = p.Status,
                    Kg = p.BasculTickets.Sum(t => (int?)t.NetWeight) ?? 0
                })
                .ToListAsync();

            permits = permits.Where(p => !used.Contains(p.Id) && IsSettleType(p.SaleType))
                .OrderBy(p => p.Date).ThenBy(p => p.Id).ToList();
            if (!string.IsNullOrWhiteSpace(plate))
            {
                var pk = Norm(plate);
                permits = permits.Where(p => Norm(p.Plate).Contains(pk)).ToList();
            }

            var cycleItems = new List<SelectListItem> { new SelectListItem("همه‌ی دوره‌ها", "0", cid == 0) };
            cycleItems.AddRange(cycles.Select(c => new SelectListItem(c.Name, c.Id.ToString(), c.Id == cid)));
            ViewBag.CycleItems = cycleItems;
            ViewBag.CycleId = cid;
            ViewBag.Plate = plate;

            return View(permits);
        }

        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Roles = "Manager,SalesManager")]
        public async Task<IActionResult> Create(int[] permitIds, int? cycleId)
        {
            if (permitIds == null || permitIds.Length == 0)
            {
                TempData["Warning"] = "حداقل یک برگه‌ی سورتینگ را انتخاب کنید.";
                return RedirectToAction(nameof(Create), new { cycleId });
            }

            var permits = await _db.SortingExitPermits
                .Include(p => p.BasculTickets)
                .Where(p => permitIds.Contains(p.Id))
                .ToListAsync();

            if (permits.Count != permitIds.Distinct().Count() || permits.Any(p => p.IsCancelled) || permits.Any(p => !p.BasculTickets.Any()))
            {
                TempData["Warning"] = "فقط برگه‌های توزین‌شده (دارای قبض باسکول) قابل ثبت در صافی هستند.";
                return RedirectToAction(nameof(Create), new { cycleId });
            }

            if (await _db.SettlementLines.AnyAsync(l => permitIds.Contains(l.SortingExitPermitId)))
            {
                TempData["Warning"] = "بعضی از برگه‌های انتخابی قبلاً در صافی دیگری ثبت شده‌اند.";
                return RedirectToAction(nameof(Create), new { cycleId });
            }

            var types = permits.Select(p => SortingMovement.CanonicalSaleType(p.SaleType)).Distinct().ToList();
            if (types.Count != 1 || types[0] == null || !IsSettleType(types[0]))
            {
                TempData["Warning"] = "برگه‌های یک صافی باید همگی از یک نوع فروش (نقدی، میدان یا هدیه) باشند؛ «جابجایی» در صافی ثبت نمی‌شود.";
                return RedirectToAction(nameof(Create), new { cycleId });
            }

            var products = await _db.Products.AsNoTracking().ToListAsync();
            string saleType = types[0]!;

            var s = new SalesSettlement
            {
                SaleType = saleType,
                HarvestCycleId = permits.Select(p => p.HarvestCycleId).FirstOrDefault(c => c.HasValue),
                VehiclePlate = permits.Select(p => p.VehiclePlate).FirstOrDefault(v => !string.IsNullOrWhiteSpace(v)),
                ExitDate = permits.Select(p => p.Date).Where(d => !string.IsNullOrWhiteSpace(d)).OrderBy(d => d).FirstOrDefault(),
                CreatedAt = DateTime.Now,
                CreatedBy = User.Identity?.Name
            };

            foreach (var p in permits.OrderBy(p => p.Date).ThenBy(p => p.Id))
            {
                var line = new SettlementLine
                {
                    SortingExitPermitId = p.Id,
                    BasketCount = p.BasketCount,
                    OriginWeight = p.BasculTickets.Sum(t => (decimal)t.NetWeight),
                    PricePerKg = saleType == SortingMovement.Cash ? await LookupPriceAsync(p, products) : 0m
                };
                s.Lines.Add(line);
            }

            SettlementCalculator.Calculate(s);
            _db.SalesSettlements.Add(s);
            await _db.SaveChangesAsync();

            TempData["Msg"] = "صافی ساخته شد. وزن میدان، فی، هزینه‌ها و واریزی را تکمیل کنید.";
            return RedirectToAction(nameof(Edit), new { id = s.Id });
        }

        // ------------------------------------------------------------
        // ویرایش / مشاهده
        // ------------------------------------------------------------
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var s = await _db.SalesSettlements.AsNoTracking()
                .Include(x => x.Buyer)
                .Include(x => x.Lines).ThenInclude(l => l.Permit)
                .FirstOrDefaultAsync(x => x.Id == id);
            if (s == null) return NotFound();

            var products = await _db.Products.AsNoTracking().ToListAsync();
            var (maxDelay, maxComm) = await SettlementSettings.LoadAsync(_db);

            var buyers = await _db.Buyers.AsNoTracking().OrderBy(b => b.Name).ToListAsync();
            ViewBag.BuyerItems = buyers
                .Select(b => new SelectListItem(b.Name + (string.IsNullOrWhiteSpace(b.City) ? "" : " — " + b.City), b.Id.ToString(), b.Id == s.BuyerId))
                .ToList();
            ViewBag.Warnings = SettlementCalculator.Check(s, products, maxDelay, maxComm);
            ViewBag.CanEdit = User.IsInRole("Manager") || User.IsInRole("SalesManager");
            ViewBag.CanConfirm = User.IsInRole("Manager") || User.IsInRole("Accountant");
            ViewBag.PaymentLocked = s.PaymentConfirmedAt != null && !User.IsInRole("Manager");

            return View(s);
        }

        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Roles = "Manager,SalesManager")]
        public async Task<IActionResult> Edit(SettlementEditVm vm)
        {
            var s = await _db.SalesSettlements
                .Include(x => x.Lines).ThenInclude(l => l.Permit).ThenInclude(p => p!.BasculTickets)
                .FirstOrDefaultAsync(x => x.Id == vm.Id);
            if (s == null) return NotFound();

            bool isManager = User.IsInRole("Manager");
            bool paymentLocked = s.PaymentConfirmedAt != null && !isManager;
            string type = SortingMovement.CanonicalSaleType(s.SaleType) ?? "";
            bool isMarket = type == SortingMovement.Market;
            bool isCash = type == SortingMovement.Cash;
            var errors = new List<string>();

            var settlementDate = NormDate(vm.SettlementDate, "تاریخ صافی", errors);
            var exitDate = NormDate(vm.ExitDate, "تاریخ خروج از مبدا", errors);
            var paymentDate = paymentLocked ? s.PaymentDate : NormDate(vm.PaymentDate, "تاریخ واریزی", errors);

            string? authNumber = Clean(vm.ExitAuthorizationNumber);
            if (authNumber != null)
            {
                if (!s.Lines.All(l => l.Permit != null && SalesStatus.IsSaleConfirmed(l.Permit.Status)))
                    errors.Add("شماره مجوز خروج فقط پس از تأیید فروش همه‌ی برگه‌های این صافی قابل ثبت است.");
                else if (await _db.SalesSettlements.AnyAsync(x => x.Id != s.Id && x.ExitAuthorizationNumber == authNumber))
                    errors.Add("این شماره مجوز خروج قبلاً برای صافی دیگری ثبت شده است.");
            }

            if (vm.BuyerId.HasValue && !await _db.Buyers.AnyAsync(b => b.Id == vm.BuyerId.Value))
                errors.Add("بارفروش انتخاب‌شده معتبر نیست.");

            if (vm.CommissionPercent.HasValue && (vm.CommissionPercent.Value < 0 || vm.CommissionPercent.Value > 100))
                errors.Add("درصد کمیسیون باید بین ۰ و ۱۰۰ باشد.");

            if (vm.CommissionAmount < 0 || vm.FreightAmount < 0 || vm.LaborAmount < 0 || vm.TollsAmount < 0
                || vm.PackagingAmount < 0 || vm.OtherAmount < 0)
                errors.Add("مبلغ هزینه‌ها نمی‌تواند منفی باشد.");

            if (vm.Lines.Any(l => l.PricePerKg < 0 || (l.MarketWeight.HasValue && l.MarketWeight.Value < 0)))
                errors.Add("وزن و فی نمی‌توانند منفی باشند.");

            if (errors.Count > 0)
            {
                TempData["Warning"] = string.Join(" | ", errors);
                return RedirectToAction(nameof(Edit), new { id = s.Id });
            }

            var products = await _db.Products.AsNoTracking().ToListAsync();

            s.SettlementNumber = Clean(vm.SettlementNumber);
            s.SettlementDate = settlementDate;
            s.BuyerId = vm.BuyerId;
            s.VehiclePlate = Clean(vm.VehiclePlate);
            s.WaybillNumber = Clean(vm.WaybillNumber);
            s.ExitDate = exitDate;
            s.ExitAuthorizationNumber = authNumber;
            s.Notes = Clean(vm.Notes);

            s.CommissionPercent = vm.CommissionPercent;
            s.CommissionAmount = vm.CommissionAmount;
            s.FreightAmount = vm.FreightAmount;
            s.LaborAmount = vm.LaborAmount;
            s.TollsAmount = vm.TollsAmount;
            s.PackagingAmount = vm.PackagingAmount;
            s.OtherAmount = vm.OtherAmount;
            s.PrintedNetAmount = isMarket ? vm.PrintedNetAmount : null;

            if (!paymentLocked)
            {
                var track = Clean(vm.PaymentTrackingNumber);
                // با تغییر شماره پیگیری یا تاریخ واریزی، تأیید قبلی حسابدار باطل می‌شود
                if (track != s.PaymentTrackingNumber || paymentDate != s.PaymentDate)
                {
                    s.PaymentConfirmedAt = null;
                    s.PaymentConfirmedBy = null;
                }
                s.PaymentTrackingNumber = track;
                s.PaymentDate = paymentDate;
            }

            foreach (var lv in vm.Lines)
            {
                var line = s.Lines.FirstOrDefault(l => l.Id == lv.Id);
                if (line == null) continue;

                line.MarketWeight = isMarket ? lv.MarketWeight : null;
                line.PricePerKg = lv.PricePerKg;
                if (isCash && line.PricePerKg <= 0m && line.Permit != null)
                    line.PricePerKg = await LookupPriceAsync(line.Permit, products);
            }

            // وزن مبدا و تعداد سبد را از وضعیت فعلی برگه‌ها تازه کن
            foreach (var line in s.Lines)
            {
                if (line.Permit == null) continue;
                line.OriginWeight = line.Permit.BasculTickets.Sum(t => (decimal)t.NetWeight);
                line.BasketCount = line.Permit.BasketCount;
            }

            SettlementCalculator.Calculate(s);
            await _db.SaveChangesAsync();

            TempData["Msg"] = "صافی ذخیره و محاسبه شد.";
            return RedirectToAction(nameof(Edit), new { id = s.Id });
        }

        // ------------------------------------------------------------
        // تأیید واریزی توسط حسابدار
        // ------------------------------------------------------------
        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Roles = "Manager,Accountant")]
        public async Task<IActionResult> ConfirmPayment(int id, bool backToList = false)
        {
            var s = await _db.SalesSettlements.FirstOrDefaultAsync(x => x.Id == id);
            if (s == null) return NotFound();

            if (string.IsNullOrWhiteSpace(s.PaymentTrackingNumber) || string.IsNullOrWhiteSpace(s.PaymentDate))
            {
                TempData["Warning"] = "برای تأیید، تاریخ واریزی و شماره پیگیری باید ثبت شده باشد.";
            }
            else
            {
                s.PaymentConfirmedBy = User.Identity?.Name;
                s.PaymentConfirmedAt = DateTime.Now;
                await _db.SaveChangesAsync();
                TempData["Msg"] = "شماره پیگیری واریزی تأیید شد.";
            }

            return backToList
                ? RedirectToAction(nameof(Index), new { cycleId = s.HarvestCycleId ?? 0, focusId = id })
                : RedirectToAction(nameof(Edit), new { id });
        }

        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Roles = "Manager")]
        public async Task<IActionResult> UnconfirmPayment(int id)
        {
            var s = await _db.SalesSettlements.FirstOrDefaultAsync(x => x.Id == id);
            if (s == null) return NotFound();

            s.PaymentConfirmedBy = null;
            s.PaymentConfirmedAt = null;
            await _db.SaveChangesAsync();

            TempData["Msg"] = "تأیید واریزی برداشته شد.";
            return RedirectToAction(nameof(Edit), new { id });
        }

        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Roles = "Manager")]
        public async Task<IActionResult> Delete(int id)
        {
            var s = await _db.SalesSettlements.Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == id);
            if (s == null) return NotFound();

            int cid = s.HarvestCycleId ?? 0;
            _db.SalesSettlements.Remove(s);
            await _db.SaveChangesAsync();

            TempData["Msg"] = "صافی حذف شد؛ برگه‌های آن دوباره آزاد شدند.";
            return RedirectToAction(nameof(Index), new { cycleId = cid });
        }
    }
}
