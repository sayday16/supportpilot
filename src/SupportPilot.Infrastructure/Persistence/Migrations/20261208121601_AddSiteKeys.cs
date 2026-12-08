using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SupportPilot.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSiteKeys : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "SiteKeyId",
                table: "conversations",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VisitorId",
                table: "conversations",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "site_keys",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    PublicKey = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    AllowedOrigins = table.Column<List<string>>(type: "text[]", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RevokedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_site_keys", x => x.Id);
                    table.ForeignKey(
                        name: "FK_site_keys_tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_conversations_SiteKeyId",
                table: "conversations",
                column: "SiteKeyId");

            migrationBuilder.CreateIndex(
                name: "IX_site_keys_PublicKey",
                table: "site_keys",
                column: "PublicKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_site_keys_TenantId_CreatedAt",
                table: "site_keys",
                columns: new[] { "TenantId", "CreatedAt" });

            migrationBuilder.AddForeignKey(
                name: "FK_conversations_site_keys_SiteKeyId",
                table: "conversations",
                column: "SiteKeyId",
                principalTable: "site_keys",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_conversations_site_keys_SiteKeyId",
                table: "conversations");

            migrationBuilder.DropTable(
                name: "site_keys");

            migrationBuilder.DropIndex(
                name: "IX_conversations_SiteKeyId",
                table: "conversations");

            migrationBuilder.DropColumn(
                name: "SiteKeyId",
                table: "conversations");

            migrationBuilder.DropColumn(
                name: "VisitorId",
                table: "conversations");
        }
    }
}
