using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FruitBilling.Web.Models
{
    public class HarvestCycle
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "عنوان دوره الزامی است")]
        [StringLength(100)]
        [Display(Name = "عنوان دوره برداشت")]
        public string Name { get; set; } = string.Empty;

        [Display(Name = "سال زراعی")]
        public int Year { get; set; }


        // 🆕 ارتباط با گونه (نه محصول)
        public int? CategoryId { get; set; }
        [ForeignKey("CategoryId")]
        [Display(Name = "گونه مربوطه")]
        public Category? Category { get; set; }

        [StringLength(10)]
        [Display(Name = "تاریخ شروع (شمسی)")]
        public string? StartDate { get; set; }

        [StringLength(10)]
        [Display(Name = "تاریخ پایان (شمسی)")]
        public string? EndDate { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public List<HarvestCycleCategory> HarvestCycleCategories { get; set; } = new();

        // رابطه قدیمی تک‌گونه برای سازگاری با داده‌ها و کدهای فعلی حفظ شده است.
        public List<FruitExitPermit> FruitExitPermits { get; set; } = new();
        public List<SortingExitPermit> SortingExitPermits { get; set; } = new();
    }
}