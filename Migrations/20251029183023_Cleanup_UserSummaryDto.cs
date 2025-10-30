using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AFHP_NewsSite.Migrations
{
    /// <inheritdoc />
    public partial class Cleanup_UserSummaryDto : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UserSummaryDto");

            migrationBuilder.RenameColumn(
                name: "PaidUntil",
                table: "Payment",
                newName: "PaidUntilUtc");

            migrationBuilder.RenameColumn(
                name: "NextBilling",
                table: "Payment",
                newName: "NextBillingUtc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "PaidUntilUtc",
                table: "Payment",
                newName: "PaidUntil");

            migrationBuilder.RenameColumn(
                name: "NextBillingUtc",
                table: "Payment",
                newName: "NextBilling");

            migrationBuilder.CreateTable(
                name: "UserSummaryDto",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Email = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Roles = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserSummaryDto", x => x.Id);
                });
        }
    }
}
