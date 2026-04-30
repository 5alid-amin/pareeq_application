using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace bareeq.Migrations
{
    /// <inheritdoc />
    public partial class AddRepresentativeUserIdToVehicles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "RepresentativeUserId",
                schema: "Car",
                table: "Vehicles",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Vehicles_RepresentativeUserId",
                schema: "Car",
                table: "Vehicles",
                column: "RepresentativeUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Vehicles_Users_RepresentativeUserId",
                schema: "Car",
                table: "Vehicles",
                column: "RepresentativeUserId",
                principalSchema: "Auth",
                principalTable: "Users",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Vehicles_Users_RepresentativeUserId",
                schema: "Car",
                table: "Vehicles");

            migrationBuilder.DropIndex(
                name: "IX_Vehicles_RepresentativeUserId",
                schema: "Car",
                table: "Vehicles");

            migrationBuilder.DropColumn(
                name: "RepresentativeUserId",
                schema: "Car",
                table: "Vehicles");
        }
    }
}
