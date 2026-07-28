using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using HolidayTracker.Infrastructure.Data;

#nullable disable

namespace HolidayTracker.Infrastructure.Migrations
{
    [DbContext(typeof(HolidayTrackerDbContext))]
    [Migration("20260625120000_SetCountryCodeLengthTo2")]
    public partial class SetCountryCodeLengthTo2 : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "CountryCode",
                table: "Holidays",
                type: "nvarchar(2)",
                maxLength: 2,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(3)",
                oldMaxLength: 3);

            migrationBuilder.DropPrimaryKey(
                name: "PK_HolidayIngestionCheckpoints",
                table: "HolidayIngestionCheckpoints");

            migrationBuilder.AlterColumn<string>(
                name: "CountryCode",
                table: "HolidayIngestionCheckpoints",
                type: "nvarchar(2)",
                maxLength: 2,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(3)",
                oldMaxLength: 3);

            migrationBuilder.AddPrimaryKey(
                name: "PK_HolidayIngestionCheckpoints",
                table: "HolidayIngestionCheckpoints",
                column: "CountryCode")
                .Annotation("SqlServer:Clustered", false);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "CountryCode",
                table: "Holidays",
                type: "nvarchar(3)",
                maxLength: 3,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(2)",
                oldMaxLength: 2);

            migrationBuilder.DropPrimaryKey(
                name: "PK_HolidayIngestionCheckpoints",
                table: "HolidayIngestionCheckpoints");

            migrationBuilder.AlterColumn<string>(
                name: "CountryCode",
                table: "HolidayIngestionCheckpoints",
                type: "nvarchar(3)",
                maxLength: 3,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(2)",
                oldMaxLength: 2);

            migrationBuilder.AddPrimaryKey(
                name: "PK_HolidayIngestionCheckpoints",
                table: "HolidayIngestionCheckpoints",
                column: "CountryCode")
                .Annotation("SqlServer:Clustered", false);
        }
    }
}
