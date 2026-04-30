using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketingNotificationService.Migrations
{
    /// <inheritdoc />
    public partial class AddTotalRegisteredAccountsCount : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TotalRegisteredAccountsCount",
                table: "LandingPageStats",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TotalRegisteredAccountsCount",
                table: "LandingPageStats");
        }
    }
}
