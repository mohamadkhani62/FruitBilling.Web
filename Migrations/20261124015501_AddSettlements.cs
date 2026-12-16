using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FruitBilling.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddSettlements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "AllowedLossPercent",
                table: "Products",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "MaxCommissionPercent",
                table: "Products",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AppSettings",
                columns: table => new
                {
                    Key = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Value = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppSettings", x => x.Key);
                });

            migrationBuilder.CreateTable(
                name: "Buyers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    City = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DefaultCommissionPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    Phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Buyers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DailyPrices",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Date = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    Grade = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    PricePerKg = table.Column<decimal>(type: "decimal(18,0)", precision: 18, scale: 0, nullable: false),
                    Note = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DailyPrices", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DailyPrices_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SalesSettlements",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    HarvestCycleId = table.Column<int>(type: "int", nullable: true),
                    SettlementNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    SettlementDate = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    SaleType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    BuyerId = table.Column<int>(type: "int", nullable: true),
                    VehiclePlate = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    WaybillNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    ExitDate = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    ExitAuthorizationNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    CommissionPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    CommissionAmount = table.Column<decimal>(type: "decimal(18,0)", precision: 18, scale: 0, nullable: false),
                    FreightAmount = table.Column<decimal>(type: "decimal(18,0)", precision: 18, scale: 0, nullable: false),
                    LaborAmount = table.Column<decimal>(type: "decimal(18,0)", precision: 18, scale: 0, nullable: false),
                    TollsAmount = table.Column<decimal>(type: "decimal(18,0)", precision: 18, scale: 0, nullable: false),
                    PackagingAmount = table.Column<decimal>(type: "decimal(18,0)", precision: 18, scale: 0, nullable: false),
                    OtherAmount = table.Column<decimal>(type: "decimal(18,0)", precision: 18, scale: 0, nullable: false),
                    OriginWeight = table.Column<decimal>(type: "decimal(18,1)", precision: 18, scale: 1, nullable: false),
                    MarketWeight = table.Column<decimal>(type: "decimal(18,1)", precision: 18, scale: 1, nullable: false),
                    GrossAmount = table.Column<decimal>(type: "decimal(18,0)", precision: 18, scale: 0, nullable: false),
                    TotalCosts = table.Column<decimal>(type: "decimal(18,0)", precision: 18, scale: 0, nullable: false),
                    NetAmount = table.Column<decimal>(type: "decimal(18,0)", precision: 18, scale: 0, nullable: false),
                    PrintedNetAmount = table.Column<decimal>(type: "decimal(18,0)", precision: 18, scale: 0, nullable: true),
                    PaymentDate = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    PaymentTrackingNumber = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    PaymentConfirmedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PaymentConfirmedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesSettlements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SalesSettlements_Buyers_BuyerId",
                        column: x => x.BuyerId,
                        principalTable: "Buyers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SalesSettlements_HarvestCycles_HarvestCycleId",
                        column: x => x.HarvestCycleId,
                        principalTable: "HarvestCycles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SettlementLines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SettlementId = table.Column<int>(type: "int", nullable: false),
                    SortingExitPermitId = table.Column<int>(type: "int", nullable: false),
                    BasketCount = table.Column<int>(type: "int", nullable: true),
                    OriginWeight = table.Column<decimal>(type: "decimal(18,1)", precision: 18, scale: 1, nullable: false),
                    MarketWeight = table.Column<decimal>(type: "decimal(18,1)", precision: 18, scale: 1, nullable: true),
                    PricePerKg = table.Column<decimal>(type: "decimal(18,0)", precision: 18, scale: 0, nullable: false),
                    GrossAmount = table.Column<decimal>(type: "decimal(18,0)", precision: 18, scale: 0, nullable: false),
                    CommissionAmount = table.Column<decimal>(type: "decimal(18,0)", precision: 18, scale: 0, nullable: false),
                    OtherCostsShare = table.Column<decimal>(type: "decimal(18,0)", precision: 18, scale: 0, nullable: false),
                    NetAmount = table.Column<decimal>(type: "decimal(18,0)", precision: 18, scale: 0, nullable: false),
                    LossKg = table.Column<decimal>(type: "decimal(18,1)", precision: 18, scale: 1, nullable: false),
                    LossPercent = table.Column<decimal>(type: "decimal(9,2)", precision: 9, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SettlementLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SettlementLines_SalesSettlements_SettlementId",
                        column: x => x.SettlementId,
                        principalTable: "SalesSettlements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SettlementLines_SortingExitPermits_SortingExitPermitId",
                        column: x => x.SortingExitPermitId,
                        principalTable: "SortingExitPermits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Buyers_Name",
                table: "Buyers",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "IX_DailyPrices_Date_ProductId_Grade",
                table: "DailyPrices",
                columns: new[] { "Date", "ProductId", "Grade" },
                unique: true,
                filter: "[Grade] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_DailyPrices_ProductId",
                table: "DailyPrices",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesSettlements_BuyerId",
                table: "SalesSettlements",
                column: "BuyerId");

            migrationBuilder.CreateIndex(
                name: "IX_SalesSettlements_ExitAuthorizationNumber",
                table: "SalesSettlements",
                column: "ExitAuthorizationNumber",
                unique: true,
                filter: "[ExitAuthorizationNumber] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SalesSettlements_HarvestCycleId",
                table: "SalesSettlements",
                column: "HarvestCycleId");

            migrationBuilder.CreateIndex(
                name: "IX_SettlementLines_SettlementId",
                table: "SettlementLines",
                column: "SettlementId");

            migrationBuilder.CreateIndex(
                name: "IX_SettlementLines_SortingExitPermitId",
                table: "SettlementLines",
                column: "SortingExitPermitId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AppSettings");

            migrationBuilder.DropTable(
                name: "DailyPrices");

            migrationBuilder.DropTable(
                name: "SettlementLines");

            migrationBuilder.DropTable(
                name: "SalesSettlements");

            migrationBuilder.DropTable(
                name: "Buyers");

            migrationBuilder.DropColumn(
                name: "AllowedLossPercent",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "MaxCommissionPercent",
                table: "Products");
        }
    }
}
