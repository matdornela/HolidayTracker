using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HolidayTracker.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceIsPublicWithHolidayTypesJson : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Holiday_Year_CountryCode_IsWeekend_IsPublic",
                table: "Holidays");

            migrationBuilder.DropColumn(
                name: "IsPublic",
                table: "Holidays");

            migrationBuilder.AddColumn<string>(
                name: "HolidayTypesJson",
                table: "Holidays",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Holiday_Year_CountryCode_IsWeekend",
                table: "Holidays",
                columns: new[] { "Year", "CountryCode", "IsWeekend" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Holiday_Year_CountryCode_IsWeekend",
                table: "Holidays");

            migrationBuilder.DropColumn(
                name: "HolidayTypesJson",
                table: "Holidays");

            migrationBuilder.AddColumn<bool>(
                name: "IsPublic",
                table: "Holidays",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_Holiday_Year_CountryCode_IsWeekend_IsPublic",
                table: "Holidays",
                columns: new[] { "Year", "CountryCode", "IsWeekend", "IsPublic" });
        }
    }
}
