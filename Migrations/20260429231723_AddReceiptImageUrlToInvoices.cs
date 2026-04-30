using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace bareeq.Migrations
{
    /// <inheritdoc />
    public partial class AddReceiptImageUrlToInvoices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ReceiptImageUrl",
                schema: "Car",
                table: "Invoices",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ReceiptImageUrl",
                schema: "Car",
                table: "Invoices");
        }
    }
}
