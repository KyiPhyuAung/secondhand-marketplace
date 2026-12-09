using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Marketplace.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddNexoraPrivacySettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Audience",
                table: "DeviceListings",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "DefaultListingAudience",
                table: "AspNetUsers",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "DisableFriendRequests",
                table: "AspNetUsers",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "HideFromPeople",
                table: "AspNetUsers",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "MuteInterestPopups",
                table: "AspNetUsers",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "MuteMessagePopups",
                table: "AspNetUsers",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "ProfileAudience",
                table: "AspNetUsers",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Audience",
                table: "DeviceListings");

            migrationBuilder.DropColumn(
                name: "DefaultListingAudience",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "DisableFriendRequests",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "HideFromPeople",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "MuteInterestPopups",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "MuteMessagePopups",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "ProfileAudience",
                table: "AspNetUsers");
        }
    }
}
