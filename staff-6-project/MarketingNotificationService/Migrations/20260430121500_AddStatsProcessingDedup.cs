using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketingNotificationService.Migrations
{
    /// <inheritdoc />
    public partial class AddStatsProcessingDedup : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "StatsProcessingDedups",
                columns: table => new
                {
                    EventKind = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    EntityKey = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                    FirstProcessedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StatsProcessingDedups", x => new { x.EventKind, x.EntityKey });
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StatsProcessingDedups");
        }
    }
}
