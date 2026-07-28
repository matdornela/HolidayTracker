using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HolidayTracker.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddIsPublicHolidayAndQueryIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Holiday_CountryCode_Date_Clustered",
                table: "Holidays");

            migrationBuilder.AddColumn<bool>(
                name: "IsPublicHoliday",
                table: "Holidays",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql("""
                UPDATE [Holidays]
                SET [IsPublicHoliday] = CASE
                    WHEN [TypesJson] LIKE '%"Public"%' OR [TypesJson] LIKE '%"public"%'
                        THEN 1
                    ELSE 0
                END
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Holiday_CountryCode_Date_Clustered",
                table: "Holidays",
                columns: new[] { "CountryCode", "Date" })
                .Annotation("SqlServer:Clustered", true)
                .Annotation("SqlServer:Include", new[] { "LocalName", "IsPublicHoliday", "IsWeekend" });

            migrationBuilder.CreateIndex(
                name: "IX_Holiday_Date_CountryCode",
                table: "Holidays",
                columns: new[] { "Date", "CountryCode" })
                .Annotation("SqlServer:Include", new[] { "LocalName" });

            migrationBuilder.CreateIndex(
                name: "IX_Holiday_PublicWeekday_Country_Flags_Date",
                table: "Holidays",
                columns: new[] { "CountryCode", "IsPublicHoliday", "IsWeekend", "Date" },
                filter: "[IsPublicHoliday] = 1 AND [IsWeekend] = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Holiday_CountryCode_Date_Clustered",
                table: "Holidays");

            migrationBuilder.DropIndex(
                name: "IX_Holiday_Date_CountryCode",
                table: "Holidays");

            migrationBuilder.DropIndex(
                name: "IX_Holiday_PublicWeekday_Country_Flags_Date",
                table: "Holidays");

            migrationBuilder.DropColumn(
                name: "IsPublicHoliday",
                table: "Holidays");

            migrationBuilder.CreateIndex(
                name: "IX_Holiday_CountryCode_Date_Clustered",
                table: "Holidays",
                columns: new[] { "CountryCode", "Date" })
                .Annotation("SqlServer:Clustered", true);
        }
    }
}
