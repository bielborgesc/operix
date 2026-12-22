using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Operix.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class NormalizeSkusAndSaleRequestHash : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RequestHash",
                table: "Sales",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            // SKUs become trimmed capitals (the domain now stores them so). The index is dropped while the
            // data changes, because "abc" and "ABC" collide as soon as the first one is rewritten.
            migrationBuilder.DropIndex(name: "IX_ProductVariants_CompanyId_SKU", table: "ProductVariants");
            migrationBuilder.Sql("""
                UPDATE "ProductVariants" SET "SKU" = NULLIF(upper(btrim("SKU")), '') WHERE "SKU" IS NOT NULL;
                """);
            // SKUs that only differed by case: the oldest keeps the code, the others get a visible suffix to fix by hand.
            migrationBuilder.Sql("""
                WITH ranked AS (
                    SELECT "Id", row_number() OVER (PARTITION BY "CompanyId", "SKU" ORDER BY "Id") AS n
                    FROM "ProductVariants" WHERE "SKU" IS NOT NULL)
                UPDATE "ProductVariants" v SET "SKU" = left(v."SKU", 50) || '-DUP' || ranked.n
                FROM ranked WHERE v."Id" = ranked."Id" AND ranked.n > 1;
                """);
            migrationBuilder.CreateIndex(
                name: "IX_ProductVariants_CompanyId_SKU",
                table: "ProductVariants",
                columns: new[] { "CompanyId", "SKU" },
                unique: true,
                filter: "\"SKU\" IS NOT NULL");

            // Decision 7 of the PDV plan: the implicit variant gives way to the real ones. Only variants that
            // were never used are removed: no SKU, price, attributes or stock, no sale and no stock movement,
            // in a product that keeps another, real variant (so no product is left without variants).
            migrationBuilder.Sql("""
                DELETE FROM "ProductVariants" v
                WHERE v."SKU" IS NULL AND v."PriceOverride" IS NULL AND v."StockQuantity" = 0
                  AND NOT EXISTS (SELECT 1 FROM "ProductVariantAttributeValues" a WHERE a."ProductVariantId" = v."Id")
                  AND NOT EXISTS (SELECT 1 FROM "SaleItems" i WHERE i."ProductVariantId" = v."Id")
                  AND NOT EXISTS (SELECT 1 FROM "StockMovements" m WHERE m."ProductVariantId" = v."Id")
                  AND EXISTS (
                      SELECT 1 FROM "ProductVariants" o
                      WHERE o."ProductId" = v."ProductId" AND o."Id" <> v."Id"
                        AND (o."SKU" IS NOT NULL OR o."PriceOverride" IS NOT NULL OR o."StockQuantity" <> 0
                             OR EXISTS (SELECT 1 FROM "ProductVariantAttributeValues" oa WHERE oa."ProductVariantId" = o."Id")));
                """);
        }

        /// <inheritdoc />
        // The SKU normalization and the removed implicit variants are not restored.
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RequestHash",
                table: "Sales");
        }
    }
}
