namespace FruitBilling.Web.Models
{
    public class SettlementLineVm
    {
        public int Id { get; set; }
        public decimal? MarketWeight { get; set; }
        public decimal PricePerKg { get; set; }
    }

    public class SettlementEditVm
    {
        public int Id { get; set; }
        public string? SettlementNumber { get; set; }
        public string? SettlementDate { get; set; }
        public int? BuyerId { get; set; }
        public string? VehiclePlate { get; set; }
        public string? WaybillNumber { get; set; }
        public string? ExitDate { get; set; }
        public string? ExitAuthorizationNumber { get; set; }

        public decimal? CommissionPercent { get; set; }
        public decimal CommissionAmount { get; set; }
        public decimal FreightAmount { get; set; }
        public decimal LaborAmount { get; set; }
        public decimal TollsAmount { get; set; }
        public decimal PackagingAmount { get; set; }
        public decimal OtherAmount { get; set; }
        public decimal? PrintedNetAmount { get; set; }

        public string? PaymentDate { get; set; }
        public string? PaymentTrackingNumber { get; set; }
        public string? Notes { get; set; }

        public List<SettlementLineVm> Lines { get; set; } = new();
    }

    // برگه‌ی سورتینگ قابل ثبت در صافی
    public class EligiblePermitVm
    {
        public int Id { get; set; }
        public string? Date { get; set; }
        public string Number { get; set; } = "";
        public string? Product { get; set; }
        public string? Grade { get; set; }
        public string? Plate { get; set; }
        public string? Destination { get; set; }
        public string? SaleType { get; set; }
        public string Status { get; set; } = "";
        public int Kg { get; set; }
    }

    public class ProductLimitVm
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public decimal? AllowedLossPercent { get; set; }
        public decimal? MaxCommissionPercent { get; set; }
    }

    public class SettingsVm
    {
        public int? MaxPaymentDelayDays { get; set; }
        public decimal? MaxCommissionPercent { get; set; }
        public List<ProductLimitVm> Products { get; set; } = new();
    }
}
