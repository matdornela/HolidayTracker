using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using HolidayTracker.Infrastructure.Data;

#nullable disable

namespace HolidayTracker.Infrastructure.Migrations
{
    [DbContext(typeof(HolidayTrackerDbContext))]
    [Migration("20260625000000_DropRedundantCountryCodeIndex")]
    public partial class DropRedundantCountryCodeIndex : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Holiday_CountryCode",
                table: "Holidays");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Holiday_CountryCode",
                table: "Holidays",
                column: "CountryCode");
        }
    }
}
