using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FruitBilling.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddPermitCancellationFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CancellationReason",
                table: "SortingExitPermits",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CancelledAt",
                table: "SortingExitPermits",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CancelledByUserId",
                table: "SortingExitPermits",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsCancelled",
                table: "SortingExitPermits",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "CancellationReason",
                table: "FruitExitPermits",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CancelledAt",
                table: "FruitExitPermits",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CancelledByUserId",
                table: "FruitExitPermits",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsCancelled",
                table: "FruitExitPermits",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CancellationReason",
                table: "SortingExitPermits");

            migrationBuilder.DropColumn(
                name: "CancelledAt",
                table: "SortingExitPermits");

            migrationBuilder.DropColumn(
                name: "CancelledByUserId",
                table: "SortingExitPermits");

            migrationBuilder.DropColumn(
                name: "IsCancelled",
                table: "SortingExitPermits");

            migrationBuilder.DropColumn(
                name: "CancellationReason",
                table: "FruitExitPermits");

            migrationBuilder.DropColumn(
                name: "CancelledAt",
                table: "FruitExitPermits");

            migrationBuilder.DropColumn(
                name: "CancelledByUserId",
                table: "FruitExitPermits");

            migrationBuilder.DropColumn(
                name: "IsCancelled",
                table: "FruitExitPermits");
        }
    }
}
