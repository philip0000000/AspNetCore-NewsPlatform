using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AFHP_NewsSite.Migrations
{
    /// <inheritdoc />
    public partial class AddRegistrationDateToApplicationUser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Add the column with a proper UTC default
            migrationBuilder.AddColumn<DateTime>(
                name: "RegistrationDate",
                table: "AspNetUsers",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "SYSUTCDATETIME()"); // or "GETUTCDATE()" if you prefer

            // Backfill any existing records (safety measure)
            migrationBuilder.Sql(
                "UPDATE [AspNetUsers] SET [RegistrationDate] = SYSUTCDATETIME() WHERE [RegistrationDate] = '0001-01-01T00:00:00'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RegistrationDate",
                table: "AspNetUsers");
        }
    }
}
