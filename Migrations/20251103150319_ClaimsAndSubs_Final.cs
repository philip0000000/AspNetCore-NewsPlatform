using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AFHP_NewsSite.Migrations
{
    /// <inheritdoc />
    public partial class ClaimsAndSubs_Final : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "SubscriptionTypes",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "Categories",
                type: "bit",
                nullable: false,
                defaultValue: true);

            // Backfill just in case defaults did not apply to existing rows
            migrationBuilder.Sql("UPDATE SubscriptionTypes SET IsActive = 1 WHERE IsActive = 0");
            migrationBuilder.Sql("UPDATE Categories SET IsActive = 1 WHERE IsActive = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "SubscriptionTypes");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "Categories");
        }
    }
}
