using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SupportPilot.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddReliabilityAndLimits : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_messages_TenantId",
                table: "messages");

            migrationBuilder.AddColumn<long>(
                name: "MonthlyTokenLimit",
                table: "tenants",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_messages_TenantId_CreatedAt",
                table: "messages",
                columns: new[] { "TenantId", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_messages_TenantId_CreatedAt",
                table: "messages");

            migrationBuilder.DropColumn(
                name: "MonthlyTokenLimit",
                table: "tenants");

            migrationBuilder.CreateIndex(
                name: "IX_messages_TenantId",
                table: "messages",
                column: "TenantId");
        }
    }
}
