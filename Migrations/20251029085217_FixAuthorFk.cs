using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AFHP_NewsSite.Migrations
{
    /// <inheritdoc />
    public partial class FixAuthorFk : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // FK changes only (none shown here). Do NOT create UserSummaryDto.
            // Example if you really meant to change the FK:
            // migrationBuilder.DropForeignKey(
            //     name: "FK_Articles_AspNetUsers_AuthorId",
            //     table: "Articles");
            // migrationBuilder.AddForeignKey(
            //     name: "FK_Articles_AspNetUsers_AuthorId",
            //     table: "Articles",
            //     column: "AuthorId",
            //     principalTable: "AspNetUsers",
            //     principalColumn: "Id",
            //     onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // reverse FK changes if you added them above.
            // Do NOT drop or recreate UserSummaryDto.
        }
    }
}
