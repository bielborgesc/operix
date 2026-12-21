using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Operix.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSaleNumberUniqueIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Sales_CompanyId",
                table: "Sales");

            migrationBuilder.CreateIndex(
                name: "IX_Sales_CompanyId_Number",
                table: "Sales",
                columns: new[] { "CompanyId", "Number" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Sales_CompanyId_Number",
                table: "Sales");

            migrationBuilder.CreateIndex(
                name: "IX_Sales_CompanyId",
                table: "Sales",
                column: "CompanyId");
        }
    }
}
