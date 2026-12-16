using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FruitBilling.Web.Migrations
{
    /// <inheritdoc />
    public partial class RemoveHarvestCycleNumber : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CycleNumber",
                table: "HarvestCycles");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CycleNumber",
                table: "HarvestCycles",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }
    }
}
