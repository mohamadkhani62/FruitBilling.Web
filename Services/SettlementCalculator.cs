using System.Globalization;
using FruitBilling.Web.Data;
using FruitBilling.Web.Models;
using Microsoft.EntityFrameworkCore;
using static FruitBilling.Web.Services.ExcelImportHelper;

namespace FruitBilling.Web.Services
{
    public static class SalesStatus
    {
        public const string SaleConfirmed = "تأیید فروش";

        public static bool IsSaleConfirmed(string? status)
            => status == SaleConfirmed || status == "تأیید شده توسط فروش";
    }

    public static class SettlementSettings
    {
        public const string MaxPaymentDelayDays = "MaxPaymentDelayDays";
        public const string MaxCommissionPercent = "MaxCommissionPercent";

        public static async Task<(int? MaxDelay, decimal? MaxCommission)> LoadAsync(AppDbContext db)
        {
            var rows = await db.AppSettings.AsNoTracking()
                .Where(x => x.Key == MaxPaymentDelayDays || x.Key == MaxCommissionPercent)
                .ToListAsync();

            int? delay = null;
            decimal? commission = null;

            var d = rows.FirstOrDefault(x => x.Key == MaxPaymentDelayDays)?.Value;
            if (int.TryParse(d, out var di)) delay = di;

            var c = rows.FirstOrDefault(x => x.Key == MaxCommissionPercent)?.Value;
            if (decimal.TryParse(c, NumberStyles.Number, CultureInfo.InvariantCulture, out var cd)) commission = cd;

            return (delay, commission);
        }
    }

    public static class SettlementCalculator
    {
        // ------------------------------------------------------------
        // محاسبه‌ی مبلغ‌ها، تقسیم هزینه‌ها بین ردیف‌ها و افت
        //  - نقدی: وزن مبدا × نرخ، بدون هزینه (خالص)
        //  - هدیه: مبلغ صفر
        //  - میدان: وزن میدان × فی؛ کمیسیون به نسبت مبلغ و سایر هزینه‌ها به نسبت وزن تقسیم می‌شود
        // ------------------------------------------------------------
        public static void Calculate(SalesSettlement s)
        {
            string type = SortingMovement.CanonicalSaleType(s.SaleType) ?? "";
            bool isMarket = type == SortingMovement.Market;
            bool isGift = type == SortingMovement.Gift;
            var lines = s.Lines.OrderBy(l => l.Id).ToList();

            if (!isMarket)
            {
                s.CommissionPercent = null;
                s.CommissionAmount = 0m;
                s.FreightAmount = 0m;
                s.LaborAmount = 0m;
                s.TollsAmount = 0m;
                s.PackagingAmount = 0m;
                s.OtherAmount = 0m;
            }

            foreach (var l in lines)
            {
                if (!isMarket) l.MarketWeight = null;
                if (isGift) l.PricePerKg = 0m;

                decimal w = isMarket ? (l.MarketWeight ?? 0m) : l.OriginWeight;
                l.GrossAmount = Math.Round(w * l.PricePerKg, 0, MidpointRounding.AwayFromZero);
            }

            decimal gross = lines.Sum(l => l.GrossAmount);
            decimal commission = s.CommissionPercent.HasValue
                ? Math.Round(gross * s.CommissionPercent.Value / 100m, 0, MidpointRounding.AwayFromZero)
                : s.CommissionAmount;
            decimal other = s.FreightAmount + s.LaborAmount + s.TollsAmount + s.PackagingAmount + s.OtherAmount;

            s.CommissionAmount = commission;
            s.GrossAmount = gross;
            s.TotalCosts = commission + other;
            s.NetAmount = gross - s.TotalCosts;
            s.OriginWeight = lines.Sum(l => l.OriginWeight);
            s.MarketWeight = isMarket ? lines.Sum(l => l.MarketWeight ?? 0m) : 0m;

            decimal sumW = lines.Sum(l => isMarket ? (l.MarketWeight ?? 0m) : l.OriginWeight);
            decimal allocCommission = 0m;
            decimal allocOther = 0m;

            for (int i = 0; i < lines.Count; i++)
            {
                var l = lines[i];
                bool last = i == lines.Count - 1;
                decimal w = isMarket ? (l.MarketWeight ?? 0m) : l.OriginWeight;

                decimal cShare = last
                    ? commission - allocCommission
                    : (gross > 0m ? Math.Round(commission * l.GrossAmount / gross, 0, MidpointRounding.AwayFromZero) : 0m);
                decimal oShare = last
                    ? other - allocOther
                    : (sumW > 0m ? Math.Round(other * w / sumW, 0, MidpointRounding.AwayFromZero) : 0m);

                allocCommission += cShare;
                allocOther += oShare;

                l.CommissionAmount = cShare;
                l.OtherCostsShare = oShare;
                l.NetAmount = l.GrossAmount - cShare - oShare;

                if (isMarket && l.MarketWeight.HasValue && l.OriginWeight > 0m)
                {
                    l.LossKg = l.OriginWeight - l.MarketWeight.Value;
                    l.LossPercent = Math.Round(l.LossKg * 100m / l.OriginWeight, 2);
                }
                else
                {
                    l.LossKg = 0m;
                    l.LossPercent = 0m;
                }
            }
        }

        // ------------------------------------------------------------
        // هشدارها: افت مجاز، حداکثر کمیسیون، تأخیر واریزی، اختلاف با صافی چاپ‌شده
        // ------------------------------------------------------------
        public static List<string> Check(SalesSettlement s, IReadOnlyList<Product> products, int? maxDelayDays, decimal? maxCommissionGlobal)
        {
            var w = new List<string>();
            string type = SortingMovement.CanonicalSaleType(s.SaleType) ?? "";
            bool isMarket = type == SortingMovement.Market;
            bool isGift = type == SortingMovement.Gift;

            Product? ProductOf(SettlementLine l)
            {
                var p = l.Permit;
                if (p == null) return null;
                if (p.ProductId.HasValue) return products.FirstOrDefault(x => x.Id == p.ProductId.Value);
                var key = Norm(p.ProductType);
                return key.Length == 0 ? null : products.FirstOrDefault(x => Norm(x.Name) == key);
            }

            string P(decimal v) => v.ToString("0.##", CultureInfo.InvariantCulture);
            string M(decimal v) => v.ToString("N0", CultureInfo.InvariantCulture);

            if (!isGift && s.Lines.Any(l => l.PricePerKg <= 0m))
                w.Add("برای بعضی ردیف‌ها فی (نرخ هر کیلو) وارد نشده است.");

            if (isMarket)
            {
                if (s.Lines.Any(l => !l.MarketWeight.HasValue))
                    w.Add("برای بعضی ردیف‌ها وزن میدان وارد نشده است.");

                foreach (var l in s.Lines)
                {
                    var pr = ProductOf(l);
                    if (pr?.AllowedLossPercent != null && l.MarketWeight.HasValue && l.LossPercent > pr.AllowedLossPercent.Value)
                        w.Add($"افت {P(l.LossPercent)}٪ برای «{pr.Name}» از حد مجاز {P(pr.AllowedLossPercent.Value)}٪ بیشتر است.");
                }

                if (s.GrossAmount > 0m)
                {
                    decimal actual = s.CommissionAmount * 100m / s.GrossAmount;
                    var maxes = s.Lines.Select(ProductOf)
                        .Where(p => p != null && p.MaxCommissionPercent.HasValue)
                        .Select(p => p!.MaxCommissionPercent!.Value)
                        .ToList();
                    decimal? max = maxes.Count > 0 ? maxes.Min() : maxCommissionGlobal;
                    if (max.HasValue && actual > max.Value + 0.005m)
                        w.Add($"کمیسیون {P(Math.Round(actual, 2))}٪ از حداکثر مجاز {P(max.Value)}٪ بیشتر است.");
                }
            }

            if (!isGift && maxDelayDays.HasValue && !string.IsNullOrWhiteSpace(s.ExitDate))
            {
                bool paid = !string.IsNullOrWhiteSpace(s.PaymentDate);
                string end = paid ? s.PaymentDate! : PersianDateHelper.Today();
                var days = PersianDateHelper.DaysBetween(s.ExitDate, end);
                if (days.HasValue && days.Value > maxDelayDays.Value)
                    w.Add(paid
                        ? $"واریزی {days.Value} روز پس از خروج انجام شده (حد مجاز {maxDelayDays.Value} روز)."
                        : $"واریزی هنوز انجام نشده و {days.Value} روز از خروج گذشته است (حد مجاز {maxDelayDays.Value} روز).");
            }

            if (!isGift && !string.IsNullOrWhiteSpace(s.PaymentTrackingNumber) && s.PaymentConfirmedAt == null)
                w.Add("شماره پیگیری واریزی منتظر تأیید حسابدار است.");

            if (s.PrintedNetAmount.HasValue && Math.Abs(s.PrintedNetAmount.Value - s.NetAmount) > 1000m)
                w.Add($"صافی محاسبه‌شده با صافی چاپ‌شده‌ی میدان {M(Math.Abs(s.PrintedNetAmount.Value - s.NetAmount))} ریال اختلاف دارد.");

            return w;
        }

        public static string PayState(SalesSettlement s)
        {
            if (SortingMovement.CanonicalSaleType(s.SaleType) == SortingMovement.Gift) return "gift";
            if (s.PaymentConfirmedAt != null) return "confirmed";
            if (!string.IsNullOrWhiteSpace(s.PaymentTrackingNumber)) return "pending";
            return "unpaid";
        }

        public static string PayLabel(string state) => state switch
        {
            "gift" => "هدیه (بدون واریزی)",
            "confirmed" => "تأیید حسابدار",
            "pending" => "منتظر تأیید حسابدار",
            _ => "بدون واریزی"
        };
    }
}
