using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Operix.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class HardenTenancyMoneyAndTokens : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CompanyMembers_Users_UserId",
                table: "CompanyMembers");

            migrationBuilder.DropForeignKey(
                name: "FK_FinancialEntries_Clients_ClientId",
                table: "FinancialEntries");

            migrationBuilder.DropForeignKey(
                name: "FK_Quotes_Clients_ClientId",
                table: "Quotes");

            migrationBuilder.DropForeignKey(
                name: "FK_Quotes_Users_ResponsibleId",
                table: "Quotes");

            migrationBuilder.DropForeignKey(
                name: "FK_ServiceOrders_Clients_ClientId",
                table: "ServiceOrders");

            migrationBuilder.DropForeignKey(
                name: "FK_ServiceOrderStatusHistories_Users_ChangedById",
                table: "ServiceOrderStatusHistories");

            migrationBuilder.DropIndex(
                name: "IX_ServiceOrders_CompanyId",
                table: "ServiceOrders");

            migrationBuilder.DropIndex(
                name: "IX_Quotes_CompanyId",
                table: "Quotes");

            migrationBuilder.DropIndex(
                name: "IX_FinancialEntries_CompanyId",
                table: "FinancialEntries");

            migrationBuilder.DropIndex(
                name: "IX_CompanyMembers_CompanyId",
                table: "CompanyMembers");

            migrationBuilder.DropColumn(
                name: "FailedLoginAttempts",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "LockoutUntil",
                table: "Users");

            migrationBuilder.RenameColumn(
                name: "Token",
                table: "RefreshTokens",
                newName: "TokenHash");

            migrationBuilder.RenameColumn(
                name: "Token",
                table: "PasswordResetTokens",
                newName: "TokenHash");

            migrationBuilder.RenameColumn(
                name: "InviteToken",
                table: "CompanyMembers",
                newName: "InviteTokenHash");

            migrationBuilder.AddColumn<decimal>(
                name: "DiscountAmount",
                table: "ServiceOrders",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<Guid>(
                name: "FamilyId",
                table: "RefreshTokens",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AlterColumn<Guid>(
                name: "UserId",
                table: "CompanyMembers",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<string>(
                name: "InviteEmail",
                table: "CompanyMembers",
                type: "character varying(254)",
                maxLength: 254,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LastQuoteNumber",
                table: "Companies",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "LastServiceOrderNumber",
                table: "Companies",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            // Existing rows must satisfy the new unique indexes and token format before they are created.
            MigrateExistingData(migrationBuilder);

            migrationBuilder.CreateIndex(
                name: "IX_ServiceOrders_CompanyId_Number",
                table: "ServiceOrders",
                columns: new[] { "CompanyId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_FamilyId",
                table: "RefreshTokens",
                column: "FamilyId");

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_TokenHash",
                table: "RefreshTokens",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Quotes_CompanyId_Number",
                table: "Quotes",
                columns: new[] { "CompanyId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PasswordResetTokens_TokenHash",
                table: "PasswordResetTokens",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FinancialEntries_CompanyId_DueDate",
                table: "FinancialEntries",
                columns: new[] { "CompanyId", "DueDate" });

            migrationBuilder.CreateIndex(
                name: "IX_FinancialEntries_CompanyId_PaidAt",
                table: "FinancialEntries",
                columns: new[] { "CompanyId", "PaidAt" });

            migrationBuilder.CreateIndex(
                name: "IX_CompanyMembers_CompanyId_InviteEmail",
                table: "CompanyMembers",
                columns: new[] { "CompanyId", "InviteEmail" });

            migrationBuilder.CreateIndex(
                name: "IX_CompanyMembers_InviteTokenHash",
                table: "CompanyMembers",
                column: "InviteTokenHash",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_CompanyMembers_Users_UserId",
                table: "CompanyMembers",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_FinancialEntries_Clients_ClientId",
                table: "FinancialEntries",
                column: "ClientId",
                principalTable: "Clients",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Quotes_Clients_ClientId",
                table: "Quotes",
                column: "ClientId",
                principalTable: "Clients",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Quotes_Users_ResponsibleId",
                table: "Quotes",
                column: "ResponsibleId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ServiceOrders_Clients_ClientId",
                table: "ServiceOrders",
                column: "ClientId",
                principalTable: "Clients",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ServiceOrderStatusHistories_Users_ChangedById",
                table: "ServiceOrderStatusHistories",
                column: "ChangedById",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CompanyMembers_Users_UserId",
                table: "CompanyMembers");

            migrationBuilder.DropForeignKey(
                name: "FK_FinancialEntries_Clients_ClientId",
                table: "FinancialEntries");

            migrationBuilder.DropForeignKey(
                name: "FK_Quotes_Clients_ClientId",
                table: "Quotes");

            migrationBuilder.DropForeignKey(
                name: "FK_Quotes_Users_ResponsibleId",
                table: "Quotes");

            migrationBuilder.DropForeignKey(
                name: "FK_ServiceOrders_Clients_ClientId",
                table: "ServiceOrders");

            migrationBuilder.DropForeignKey(
                name: "FK_ServiceOrderStatusHistories_Users_ChangedById",
                table: "ServiceOrderStatusHistories");

            migrationBuilder.DropIndex(
                name: "IX_ServiceOrders_CompanyId_Number",
                table: "ServiceOrders");

            migrationBuilder.DropIndex(
                name: "IX_RefreshTokens_FamilyId",
                table: "RefreshTokens");

            migrationBuilder.DropIndex(
                name: "IX_RefreshTokens_TokenHash",
                table: "RefreshTokens");

            migrationBuilder.DropIndex(
                name: "IX_Quotes_CompanyId_Number",
                table: "Quotes");

            migrationBuilder.DropIndex(
                name: "IX_PasswordResetTokens_TokenHash",
                table: "PasswordResetTokens");

            migrationBuilder.DropIndex(
                name: "IX_FinancialEntries_CompanyId_DueDate",
                table: "FinancialEntries");

            migrationBuilder.DropIndex(
                name: "IX_FinancialEntries_CompanyId_PaidAt",
                table: "FinancialEntries");

            migrationBuilder.DropIndex(
                name: "IX_CompanyMembers_CompanyId_InviteEmail",
                table: "CompanyMembers");

            migrationBuilder.DropIndex(
                name: "IX_CompanyMembers_InviteTokenHash",
                table: "CompanyMembers");

            migrationBuilder.DropColumn(
                name: "DiscountAmount",
                table: "ServiceOrders");

            migrationBuilder.DropColumn(
                name: "FamilyId",
                table: "RefreshTokens");

            migrationBuilder.DropColumn(
                name: "InviteEmail",
                table: "CompanyMembers");

            migrationBuilder.DropColumn(
                name: "LastQuoteNumber",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "LastServiceOrderNumber",
                table: "Companies");

            migrationBuilder.RenameColumn(
                name: "TokenHash",
                table: "RefreshTokens",
                newName: "Token");

            migrationBuilder.RenameColumn(
                name: "TokenHash",
                table: "PasswordResetTokens",
                newName: "Token");

            migrationBuilder.RenameColumn(
                name: "InviteTokenHash",
                table: "CompanyMembers",
                newName: "InviteToken");

            migrationBuilder.AddColumn<int>(
                name: "FailedLoginAttempts",
                table: "Users",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "LockoutUntil",
                table: "Users",
                type: "timestamp without time zone",
                nullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "UserId",
                table: "CompanyMembers",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ServiceOrders_CompanyId",
                table: "ServiceOrders",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_Quotes_CompanyId",
                table: "Quotes",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_FinancialEntries_CompanyId",
                table: "FinancialEntries",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_CompanyMembers_CompanyId",
                table: "CompanyMembers",
                column: "CompanyId");

            migrationBuilder.AddForeignKey(
                name: "FK_CompanyMembers_Users_UserId",
                table: "CompanyMembers",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_FinancialEntries_Clients_ClientId",
                table: "FinancialEntries",
                column: "ClientId",
                principalTable: "Clients",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Quotes_Clients_ClientId",
                table: "Quotes",
                column: "ClientId",
                principalTable: "Clients",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Quotes_Users_ResponsibleId",
                table: "Quotes",
                column: "ResponsibleId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ServiceOrders_Clients_ClientId",
                table: "ServiceOrders",
                column: "ClientId",
                principalTable: "Clients",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ServiceOrderStatusHistories_Users_ChangedById",
                table: "ServiceOrderStatusHistories",
                column: "ChangedById",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        private static void MigrateExistingData(MigrationBuilder migrationBuilder)
        {
            // Tokens are now looked up by their SHA-256 hash (lowercase hex), the same format SecureToken.Hash produces.
            migrationBuilder.Sql(@"UPDATE ""RefreshTokens"" SET ""TokenHash"" = encode(sha256(convert_to(""TokenHash"", 'UTF8')), 'hex');");
            migrationBuilder.Sql(@"UPDATE ""RefreshTokens"" SET ""FamilyId"" = ""Id"";");
            migrationBuilder.Sql(@"UPDATE ""PasswordResetTokens"" SET ""TokenHash"" = encode(sha256(convert_to(""TokenHash"", 'UTF8')), 'hex');");
            migrationBuilder.Sql(@"UPDATE ""CompanyMembers"" SET ""InviteTokenHash"" = encode(sha256(convert_to(""InviteTokenHash"", 'UTF8')), 'hex') WHERE ""InviteTokenHash"" IS NOT NULL;");

            // Pending invites now remember the invited e-mail (status 1 = Invited).
            migrationBuilder.Sql(@"UPDATE ""CompanyMembers"" m SET ""InviteEmail"" = u.""Email"" FROM ""Users"" u WHERE u.""Id"" = m.""UserId"" AND m.""Status"" = 1;");

            // COUNT + 1 numbering produced duplicates; keep the oldest and add a suffix to the others.
            foreach (var table in new[] { "ServiceOrders", "Quotes" })
            {
                migrationBuilder.Sql($@"
                    WITH ranked AS (
                        SELECT ""Id"", ROW_NUMBER() OVER (PARTITION BY ""CompanyId"", ""Number"" ORDER BY ""CreatedAt"", ""Id"") AS position
                        FROM ""{table}"")
                    UPDATE ""{table}"" t SET ""Number"" = t.""Number"" || '-' || ranked.position
                    FROM ranked WHERE ranked.""Id"" = t.""Id"" AND ranked.position > 1;");
            }

            // Counters start after the highest number already used by each company.
            migrationBuilder.Sql(@"
                UPDATE ""Companies"" c SET
                    ""LastServiceOrderNumber"" = COALESCE((SELECT MAX(CAST(substring(o.""Number"" FROM '^OS-(\d+)') AS integer)) FROM ""ServiceOrders"" o WHERE o.""CompanyId"" = c.""Id""), 0),
                    ""LastQuoteNumber"" = COALESCE((SELECT MAX(CAST(substring(q.""Number"" FROM '^ORC-(\d+)') AS integer)) FROM ""Quotes"" q WHERE q.""CompanyId"" = c.""Id""), 0);");
        }
    }
}
