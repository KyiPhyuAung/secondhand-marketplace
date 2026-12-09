using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Marketplace.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddListingOwnership : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SellerId",
                table: "DeviceListings",
                type: "text",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_DeviceListings_SellerId",
                table: "DeviceListings",
                column: "SellerId");

            migrationBuilder.AddForeignKey(
                name: "FK_DeviceListings_AspNetUsers_SellerId",
                table: "DeviceListings",
                column: "SellerId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DeviceListings_AspNetUsers_SellerId",
                table: "DeviceListings");

            migrationBuilder.DropIndex(
                name: "IX_DeviceListings_SellerId",
                table: "DeviceListings");

            migrationBuilder.DropColumn(
                name: "SellerId",
                table: "DeviceListings");
        }
    }
}
