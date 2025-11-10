using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AFHP_NewsSite.Migrations
{
    /// <inheritdoc />
    public partial class Fix_Subscription_Claim_FK : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1) Create table ClaimMaster
            migrationBuilder.CreateTable(
                name: "ClaimMaster",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ClaimValue = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false), // Role|User|Both|Subscription
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedOn = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClaimMaster", x => x.Id);
                });

            // unique composite index (name can stay as-is)
            migrationBuilder.CreateIndex(
                name: "UX_ClaimMasters_TypeValueCategory",
                table: "ClaimMaster",
                columns: new[] { "ClaimType", "ClaimValue", "Category" },
                unique: true);

            // 2) Add columns on existing tables
            migrationBuilder.AddColumn<Guid>(
                name: "ClaimMasterId",
                table: "Subscriptions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "Categories",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            // 3) Index + FK
            migrationBuilder.CreateIndex(
                name: "IX_Subscriptions_ClaimMasterId",
                table: "Subscriptions",
                column: "ClaimMasterId");

            migrationBuilder.AddForeignKey(
                name: "FK_Subscriptions_ClaimMaster_ClaimMasterId",
                table: "Subscriptions",
                column: "ClaimMasterId",
                principalTable: "ClaimMaster",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey("FK_Subscriptions_ClaimMaster_ClaimMasterId", "Subscriptions");
            migrationBuilder.DropIndex("IX_Subscriptions_ClaimMasterId", "Subscriptions");
            migrationBuilder.DropColumn("ClaimMasterId", "Subscriptions");
            migrationBuilder.DropColumn("Description", "Categories");

            migrationBuilder.DropTable(name: "ClaimMaster");
        }
    }
}
