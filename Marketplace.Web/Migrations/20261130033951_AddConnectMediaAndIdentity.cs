using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Marketplace.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddConnectMediaAndIdentity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte[]>(
                name: "PhotoBytes",
                table: "ConnectMessages",
                type: "bytea",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PhotoContentType",
                table: "ConnectMessages",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "UnsentAt",
                table: "ConnectMessages",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ShareConnectEmail",
                table: "AspNetUsers",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PhotoBytes",
                table: "ConnectMessages");

            migrationBuilder.DropColumn(
                name: "PhotoContentType",
                table: "ConnectMessages");

            migrationBuilder.DropColumn(
                name: "UnsentAt",
                table: "ConnectMessages");

            migrationBuilder.DropColumn(
                name: "ShareConnectEmail",
                table: "AspNetUsers");
        }
    }
}
