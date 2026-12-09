using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Marketplace.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddNexoraSafetyAndChatPreferences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "BuyerClearedThrough",
                table: "ConnectConversations",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<bool>(
                name: "BuyerHidden",
                table: "ConnectConversations",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "BuyerMuted",
                table: "ConnectConversations",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<long>(
                name: "SellerClearedThrough",
                table: "ConnectConversations",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<bool>(
                name: "SellerHidden",
                table: "ConnectConversations",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "SellerMuted",
                table: "ConnectConversations",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "NexoraBlocks",
                columns: table => new
                {
                    BlockerId = table.Column<string>(type: "text", nullable: false),
                    BlockedId = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NexoraBlocks", x => new { x.BlockerId, x.BlockedId });
                    table.ForeignKey(
                        name: "FK_NexoraBlocks_AspNetUsers_BlockedId",
                        column: x => x.BlockedId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_NexoraBlocks_AspNetUsers_BlockerId",
                        column: x => x.BlockerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "NexoraPushDevices",
                columns: table => new
                {
                    Endpoint = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                    UserId = table.Column<string>(type: "text", nullable: false),
                    DeviceId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    P256dh = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Auth = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NexoraPushDevices", x => x.Endpoint);
                    table.ForeignKey(
                        name: "FK_NexoraPushDevices_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "NexoraReports",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ReporterId = table.Column<string>(type: "text", nullable: false),
                    ReportedId = table.Column<string>(type: "text", nullable: false),
                    Reason = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Details = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NexoraReports", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_NexoraBlocks_BlockedId",
                table: "NexoraBlocks",
                column: "BlockedId");

            migrationBuilder.CreateIndex(
                name: "IX_NexoraPushDevices_UserId_DeviceId",
                table: "NexoraPushDevices",
                columns: new[] { "UserId", "DeviceId" });

            migrationBuilder.CreateIndex(
                name: "IX_NexoraReports_ReporterId_ReportedId_CreatedAt",
                table: "NexoraReports",
                columns: new[] { "ReporterId", "ReportedId", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "NexoraBlocks");

            migrationBuilder.DropTable(
                name: "NexoraPushDevices");

            migrationBuilder.DropTable(
                name: "NexoraReports");

            migrationBuilder.DropColumn(
                name: "BuyerClearedThrough",
                table: "ConnectConversations");

            migrationBuilder.DropColumn(
                name: "BuyerHidden",
                table: "ConnectConversations");

            migrationBuilder.DropColumn(
                name: "BuyerMuted",
                table: "ConnectConversations");

            migrationBuilder.DropColumn(
                name: "SellerClearedThrough",
                table: "ConnectConversations");

            migrationBuilder.DropColumn(
                name: "SellerHidden",
                table: "ConnectConversations");

            migrationBuilder.DropColumn(
                name: "SellerMuted",
                table: "ConnectConversations");
        }
    }
}
