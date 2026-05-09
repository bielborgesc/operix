using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Operix.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddInstallmentsAndPartialPayments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "InstallmentCount",
                table: "Quotes",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PaymentType",
                table: "Quotes",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "InstallmentNumber",
                table: "FinancialEntries",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PaidAmount",
                table: "FinancialEntries",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ParentEntryId",
                table: "FinancialEntries",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TotalInstallments",
                table: "FinancialEntries",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "InstallmentCount",
                table: "Quotes");

            migrationBuilder.DropColumn(
                name: "PaymentType",
                table: "Quotes");

            migrationBuilder.DropColumn(
                name: "InstallmentNumber",
                table: "FinancialEntries");

            migrationBuilder.DropColumn(
                name: "PaidAmount",
                table: "FinancialEntries");

            migrationBuilder.DropColumn(
                name: "ParentEntryId",
                table: "FinancialEntries");

            migrationBuilder.DropColumn(
                name: "TotalInstallments",
                table: "FinancialEntries");
        }
    }
}
