using System.Globalization;
using static FruitBilling.Web.Services.ExcelImportHelper;

namespace FruitBilling.Web.Services
{
    public static class PersianDateHelper
    {
        private static readonly PersianCalendar Pc = new PersianCalendar();

        // تاریخ شمسی (yyyy/MM/dd، با ارقام فارسی یا لاتین) را به میلادی و شکل استاندارد تبدیل می‌کند
        public static bool TryParse(string? s, out DateTime g, out string norm)
        {
            g = default;
            norm = "";
            if (string.IsNullOrWhiteSpace(s)) return false;

            var parts = ToLatinDigits(s.Trim()).Split('/');
            if (parts.Length != 3
                || !int.TryParse(parts[0], out var y)
                || !int.TryParse(parts[1], out var m)
                || !int.TryParse(parts[2], out var d))
                return false;

            try
            {
                g = Pc.ToDateTime(y, m, d, 0, 0, 0, 0);
            }
            catch
            {
                return false;
            }

            norm = $"{y:0000}/{m:00}/{d:00}";
            return true;
        }

        public static string Today()
        {
            var n = DateTime.Now;
            return $"{Pc.GetYear(n):0000}/{Pc.GetMonth(n):00}/{Pc.GetDayOfMonth(n):00}";
        }

        // تعداد روز بین دو تاریخ شمسی (null اگر هرکدام نامعتبر باشد)
        public static int? DaysBetween(string? fromFa, string? toFa)
        {
            if (TryParse(fromFa, out var f, out _) && TryParse(toFa, out var t, out _))
                return (int)(t.Date - f.Date).TotalDays;
            return null;
        }
    }
}
