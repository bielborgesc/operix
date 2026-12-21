using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Operix.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UniquePendingInvitePerEmail : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CompanyMembers_CompanyId_InviteEmail",
                table: "CompanyMembers");

            // Invite e-mails are compared as stored, so old rows are normalized like the code does.
            migrationBuilder.Sql("""
                UPDATE "CompanyMembers" SET "InviteEmail" = lower(btrim("InviteEmail"))
                WHERE "InviteEmail" IS NOT NULL AND "InviteEmail" <> lower(btrim("InviteEmail"));
                """);
            // Duplicated invites (from simultaneous requests): keep one per e-mail and company, preferring a
            // pending invite and then the newest one (its link is the last one sent). The others never had a
            // user, so nothing else points to them.
            migrationBuilder.Sql("""
                DELETE FROM "CompanyMembers" m
                USING (
                    SELECT "Id", row_number() OVER (
                        PARTITION BY "CompanyId", "InviteEmail"
                        ORDER BY ("Status" = 1) DESC, "CreatedAt" DESC, "Id") AS n
                    FROM "CompanyMembers"
                    WHERE "UserId" IS NULL AND "InviteEmail" IS NOT NULL) ranked
                WHERE m."Id" = ranked."Id" AND ranked.n > 1;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_CompanyMembers_CompanyId_InviteEmail",
                table: "CompanyMembers",
                columns: new[] { "CompanyId", "InviteEmail" },
                unique: true,
                filter: "\"UserId\" IS NULL AND \"InviteEmail\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CompanyMembers_CompanyId_InviteEmail",
                table: "CompanyMembers");

            migrationBuilder.CreateIndex(
                name: "IX_CompanyMembers_CompanyId_InviteEmail",
                table: "CompanyMembers",
                columns: new[] { "CompanyId", "InviteEmail" });
        }
    }
}
