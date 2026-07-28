using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HolidayTracker.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RevertToV3LocalNamesAndTypes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Name",
                table: "Holidays",
                newName: "LocalName");

            migrationBuilder.RenameColumn(
                name: "HolidayTypesJson",
                table: "Holidays",
                newName: "TypesJson");

            migrationBuilder.RenameIndex(
                name: "UX_Holiday_CountryCode_Date_Name",
                table: "Holidays",
                newName: "UX_Holiday_CountryCode_Date_LocalName");

            migrationBuilder.AddColumn<string>(
                name: "EnglishName",
                table: "Holidays",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EnglishName",
                table: "Holidays");

            migrationBuilder.RenameColumn(
                name: "TypesJson",
                table: "Holidays",
                newName: "HolidayTypesJson");

            migrationBuilder.RenameColumn(
                name: "LocalName",
                table: "Holidays",
                newName: "Name");

            migrationBuilder.RenameIndex(
                name: "UX_Holiday_CountryCode_Date_LocalName",
                table: "Holidays",
                newName: "UX_Holiday_CountryCode_Date_Name");
        }
    }
}
