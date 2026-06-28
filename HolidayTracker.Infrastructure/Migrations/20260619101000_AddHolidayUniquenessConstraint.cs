using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using HolidayTracker.Infrastructure.Data;

#nullable disable

namespace HolidayTracker.Infrastructure.Migrations
{
    [DbContext(typeof(HolidayTrackerDbContext))]
    [Migration("20260619101000_AddHolidayUniquenessConstraint")]
    public partial class AddHolidayUniquenessConstraint : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
;WITH DuplicateRows AS
(
    SELECT
        Id,
        ROW_NUMBER() OVER (
            PARTITION BY CountryCode, [Date], LocalName
            ORDER BY Id
        ) AS RowNum
    FROM Holidays
)
DELETE FROM DuplicateRows
WHERE RowNum > 1;
");

            migrationBuilder.CreateIndex(
                name: "UX_Holiday_CountryCode_Date_LocalName",
                table: "Holidays",
                columns: new[] { "CountryCode", "Date", "LocalName" },
                unique: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_Holiday_CountryCode_Date_LocalName",
                table: "Holidays");
        }
    }
}
