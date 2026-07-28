using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HolidayTracker.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class DropHolidayYear : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Holiday_Year",
                table: "Holidays");

            migrationBuilder.DropIndex(
                name: "IX_Holiday_Year_CountryCode_IsWeekend",
                table: "Holidays");

            migrationBuilder.DropColumn(
                name: "Year",
                table: "Holidays");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Year",
                table: "Holidays",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_Holiday_Year",
                table: "Holidays",
                column: "Year");

            migrationBuilder.CreateIndex(
                name: "IX_Holiday_Year_CountryCode_IsWeekend",
                table: "Holidays",
                columns: new[] { "Year", "CountryCode", "IsWeekend" });
        }
    }
}
