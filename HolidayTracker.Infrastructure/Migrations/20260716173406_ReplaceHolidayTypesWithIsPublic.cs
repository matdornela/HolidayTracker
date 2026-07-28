using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HolidayTracker.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceHolidayTypesWithIsPublic : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsPublic",
                table: "Holidays",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.CreateIndex(
                name: "IX_Holiday_Year_CountryCode_IsWeekend_IsPublic",
                table: "Holidays",
                columns: new[] { "Year", "CountryCode", "IsWeekend", "IsPublic" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Holiday_Year_CountryCode_IsWeekend_IsPublic",
                table: "Holidays");

            migrationBuilder.DropColumn(
                name: "IsPublic",
                table: "Holidays");
        }
    }
}
