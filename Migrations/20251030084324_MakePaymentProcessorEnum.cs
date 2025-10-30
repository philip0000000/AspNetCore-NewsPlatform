using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AFHP_NewsSite.Migrations
{
    /// <inheritdoc />
    public partial class MakePaymentProcessorEnum : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "ProcessorName",
                table: "Payment",
                newName: "PaymentProcessor");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "PaymentProcessor",
                table: "Payment",
                newName: "ProcessorName");
        }
    }
}
