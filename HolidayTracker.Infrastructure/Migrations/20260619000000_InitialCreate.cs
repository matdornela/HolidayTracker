using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;
using HolidayTracker.Infrastructure.Data;

#nullable disable

namespace HolidayTracker.Infrastructure.Migrations
{
    /// <inheritdoc />
    [DbContext(typeof(HolidayTrackerDbContext))]
    [Migration("20260619000000_InitialCreate")]
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Holidays",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CountryCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    Date = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LocalName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    EnglishName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    DayOfWeek = table.Column<int>(type: "int", nullable: false),
                    IsWeekend = table.Column<bool>(type: "bit", nullable: false),
                    Year = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Holidays", x => x.Id)
                        .Annotation("SqlServer:Clustered", false);
                });

            // Create clustered composite index on (CountryCode, Date)
            migrationBuilder.CreateIndex(
                name: "IX_Holiday_CountryCode_Date_Clustered",
                table: "Holidays",
                columns: new[] { "CountryCode", "Date" },
                unique: false)
                .Annotation("SqlServer:Clustered", true);

            // Create additional non-clustered index for queries by Year
            migrationBuilder.CreateIndex(
                name: "IX_Holiday_Year",
                table: "Holidays",
                column: "Year");

            // Create index for CountryCode lookups
            migrationBuilder.CreateIndex(
                name: "IX_Holiday_CountryCode",
                table: "Holidays",
                column: "CountryCode");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Holidays");
        }
    }
}
