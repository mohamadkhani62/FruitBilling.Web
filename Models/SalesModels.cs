using System.ComponentModel.DataAnnotations;

namespace FruitBilling.Web.Models
{
    // بارفروش / خریدار (مثلاً بارفروش یک میدان میوه)
    public class Buyer
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "نام بارفروش الزامی است")]
        [StringLength(150)]
        [Display(Name = "نام بارفروش / خریدار")]
        public string Name { get; set; } = "";

        [StringLength(100)]
        [Display(Name = "شهر / میدان")]
        public string? City { get; set; }

        [Display(Name = "کمیسیون پیش‌فرض (٪)")]
        public decimal? DefaultCommissionPercent { get; set; }

        [StringLength(30)]
        [Display(Name = "تلفن")]
        public string? Phone { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }

    // نرخ روز محصول (ریال بر کیلوگرم)
    public class DailyPrice
    {
        public int Id { get; set; }

        [Required]
        [StringLength(10)]
        public string Date { get; set; } = "";

        public int ProductId { get; set; }
        public Product? Product { get; set; }

        [StringLength(50)]
        public string? Grade { get; set; }

        public decimal PricePerKg { get; set; }

        [StringLength(300)]
        public string? Note { get; set; }
    }

    // تنظیمات کلی (کلید و مقدار)
    public class AppSetting
    {
        [Key]
        [StringLength(100)]
        public string Key { get; set; } = "";

        [StringLength(200)]
        public string? Value { get; set; }
    }

    // صافی فروش: یک یا چند برگه‌ی سورتینگ از یک نوع فروش (نقدی، میدان یا هدیه)
    public class SalesSettlement
    {
        public int Id { get; set; }

        public int? HarvestCycleId { get; set; }
        public HarvestCycle? HarvestCycle { get; set; }

        [StringLength(30)]
        public string? SettlementNumber { get; set; }      // شماره صافی (برگه‌ی میدان)

        [StringLength(10)]
        public string? SettlementDate { get; set; }        // تاریخ صافی

        [StringLength(20)]
        public string SaleType { get; set; } = "";         // نقدی / میدان / هدیه

        public int? BuyerId { get; set; }
        public Buyer? Buyer { get; set; }

        [StringLength(20)]
        public string? VehiclePlate { get; set; }

        [StringLength(30)]
        public string? WaybillNumber { get; set; }         // شماره بارنامه

        [StringLength(10)]
        public string? ExitDate { get; set; }              // تاریخ خروج از مبدا

        [StringLength(30)]
        public string? ExitAuthorizationNumber { get; set; }   // شماره مجوز خروج (پس از تأیید فروش)

        // هزینه‌ها (فقط فروش میدان)
        public decimal? CommissionPercent { get; set; }
        public decimal CommissionAmount { get; set; }
        public decimal FreightAmount { get; set; }          // کرایه
        public decimal LaborAmount { get; set; }            // کارگری / تخلیه
        public decimal TollsAmount { get; set; }            // عوارض
        public decimal PackagingAmount { get; set; }        // وجه بسته
        public decimal OtherAmount { get; set; }            // سایر

        // مقدارهای محاسبه‌شده
        public decimal OriginWeight { get; set; }
        public decimal MarketWeight { get; set; }
        public decimal GrossAmount { get; set; }
        public decimal TotalCosts { get; set; }
        public decimal NetAmount { get; set; }

        public decimal? PrintedNetAmount { get; set; }      // صافی چاپ‌شده در برگه‌ی میدان (برای مقایسه)

        // واریزی
        [StringLength(10)]
        public string? PaymentDate { get; set; }

        [StringLength(40)]
        public string? PaymentTrackingNumber { get; set; }

        [StringLength(100)]
        public string? PaymentConfirmedBy { get; set; }

        public DateTime? PaymentConfirmedAt { get; set; }

        [StringLength(500)]
        public string? Notes { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [StringLength(100)]
        public string? CreatedBy { get; set; }

        public List<SettlementLine> Lines { get; set; } = new();
    }

    public class SettlementLine
    {
        public int Id { get; set; }

        public int SettlementId { get; set; }
        public SalesSettlement? Settlement { get; set; }

        public int SortingExitPermitId { get; set; }
        public SortingExitPermit? Permit { get; set; }

        public int? BasketCount { get; set; }

        public decimal OriginWeight { get; set; }           // وزن مبدا (کیلوگرم)
        public decimal? MarketWeight { get; set; }          // وزن مقصد / میدان (کیلوگرم)
        public decimal PricePerKg { get; set; }             // فی فروش (ریال)

        public decimal GrossAmount { get; set; }
        public decimal CommissionAmount { get; set; }
        public decimal OtherCostsShare { get; set; }
        public decimal NetAmount { get; set; }

        public decimal LossKg { get; set; }
        public decimal LossPercent { get; set; }
    }
}
