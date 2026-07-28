using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HolidayTracker.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AlignToNagerV4NameOnly : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_Holiday_CountryCode_Date_LocalName",
                table: "Holidays");

            migrationBuilder.DropColumn(
                name: "LocalName",
                table: "Holidays");

            migrationBuilder.RenameColumn(
                name: "EnglishName",
                table: "Holidays",
                newName: "Name");

            migrationBuilder.CreateIndex(
                name: "UX_Holiday_CountryCode_Date_Name",
                table: "Holidays",
                columns: new[] { "CountryCode", "Date", "Name" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_Holiday_CountryCode_Date_Name",
                table: "Holidays");

            migrationBuilder.RenameColumn(
                name: "Name",
                table: "Holidays",
                newName: "EnglishName");

            migrationBuilder.AddColumn<string>(
                name: "LocalName",
                table: "Holidays",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "UX_Holiday_CountryCode_Date_LocalName",
                table: "Holidays",
                columns: new[] { "CountryCode", "Date", "LocalName" },
                unique: true);
        }
    }
}
