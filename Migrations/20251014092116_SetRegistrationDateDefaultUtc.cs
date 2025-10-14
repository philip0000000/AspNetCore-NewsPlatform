using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AFHP_NewsSite.Migrations
{
    /// <inheritdoc />
    public partial class SetRegistrationDateDefaultUtc : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Backfill any existing invalid values
            migrationBuilder.Sql(
                "UPDATE [AspNetUsers] SET [RegistrationDate] = SYSUTCDATETIME() WHERE [RegistrationDate] = '0001-01-01T00:00:00'");

            // Ensure future inserts use UTC now by default
            migrationBuilder.AlterColumn<DateTime>(
                name: "RegistrationDate",
                table: "AspNetUsers",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "SYSUTCDATETIME()",   // or GETUTCDATE()
                oldClrType: typeof(DateTime),
                oldType: "datetime2");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Revert to no SQL default (EF would use CLR default if not set in code)
            migrationBuilder.AlterColumn<DateTime>(
                name: "RegistrationDate",
                table: "AspNetUsers",
                type: "datetime2",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldDefaultValueSql: "SYSUTCDATETIME()");
        }
    }
}
