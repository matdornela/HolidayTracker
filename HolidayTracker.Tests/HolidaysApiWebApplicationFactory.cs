using HolidayTracker.Core.Entities;
using HolidayTracker.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace HolidayTracker.Tests;

public class HolidaysApiWebApplicationFactory : WebApplicationFactory<Program>
{
    private static readonly InMemoryDatabaseRoot DatabaseRoot = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<HolidayTrackerDbContext>>();
            services.RemoveAll<HolidayTrackerDbContext>();

            services.AddDbContext<HolidayTrackerDbContext>(options =>
                options.UseInMemoryDatabase("holidays-api-tests", DatabaseRoot));

            using var scope = services.BuildServiceProvider().CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<HolidayTrackerDbContext>();
            db.Database.EnsureCreated();
            db.Holidays.RemoveRange(db.Holidays);
            db.SaveChanges();

            db.Holidays.AddRange(
                new Holiday
                {
                    CountryCode = "US",
                    Date = new DateTime(2026, 01, 01),
                    LocalName = "Zeta New Year",
                    EnglishName = "New Year",
                    DayOfWeek = (int)new DateTime(2026, 01, 01).DayOfWeek,
                    IsWeekend = false,
                    Year = 2026,
                    CreatedAt = DateTime.UtcNow
                },
                new Holiday
                {
                    CountryCode = "US",
                    Date = new DateTime(2026, 01, 01),
                    LocalName = "Alpha New Year",
                    EnglishName = "New Year",
                    DayOfWeek = (int)new DateTime(2026, 01, 01).DayOfWeek,
                    IsWeekend = false,
                    Year = 2026,
                    CreatedAt = DateTime.UtcNow
                },
                new Holiday
                {
                    CountryCode = "US",
                    Date = new DateTime(2026, 05, 25),
                    LocalName = "Memorial Day",
                    EnglishName = "Memorial Day",
                    DayOfWeek = (int)new DateTime(2026, 05, 25).DayOfWeek,
                    IsWeekend = false,
                    Year = 2026,
                    CreatedAt = DateTime.UtcNow
                },
                new Holiday
                {
                    CountryCode = "US",
                    Date = new DateTime(2026, 06, 19),
                    LocalName = "Juneteenth",
                    EnglishName = "Juneteenth",
                    DayOfWeek = (int)new DateTime(2026, 06, 19).DayOfWeek,
                    IsWeekend = false,
                    Year = 2026,
                    CreatedAt = DateTime.UtcNow
                },
                new Holiday
                {
                    CountryCode = "US",
                    Date = new DateTime(2026, 07, 04),
                    LocalName = "Independence Day",
                    EnglishName = "Independence Day",
                    DayOfWeek = (int)new DateTime(2026, 07, 04).DayOfWeek,
                    IsWeekend = true,
                    Year = 2026,
                    CreatedAt = DateTime.UtcNow
                },
                new Holiday
                {
                    CountryCode = "GB",
                    Date = new DateTime(2026, 01, 01),
                    LocalName = "Gamma Day",
                    EnglishName = "New Year",
                    DayOfWeek = (int)new DateTime(2026, 01, 01).DayOfWeek,
                    IsWeekend = false,
                    Year = 2026,
                    CreatedAt = DateTime.UtcNow
                },
                new Holiday
                {
                    CountryCode = "GB",
                    Date = new DateTime(2026, 01, 01),
                    LocalName = "Beta Day",
                    EnglishName = "New Year",
                    DayOfWeek = (int)new DateTime(2026, 01, 01).DayOfWeek,
                    IsWeekend = false,
                    Year = 2026,
                    CreatedAt = DateTime.UtcNow
                },
                new Holiday
                {
                    CountryCode = "GB",
                    Date = new DateTime(2026, 04, 10),
                    LocalName = "Good Friday",
                    EnglishName = "Good Friday",
                    DayOfWeek = (int)new DateTime(2026, 04, 10).DayOfWeek,
                    IsWeekend = false,
                    Year = 2026,
                    CreatedAt = DateTime.UtcNow
                },
                new Holiday
                {
                    CountryCode = "GB",
                    Date = new DateTime(2026, 12, 26),
                    LocalName = "Boxing Day",
                    EnglishName = "Boxing Day",
                    DayOfWeek = (int)new DateTime(2026, 12, 26).DayOfWeek,
                    IsWeekend = true,
                    Year = 2026,
                    CreatedAt = DateTime.UtcNow
                },
                new Holiday
                {
                    CountryCode = "DE",
                    Date = new DateTime(2026, 01, 01),
                    LocalName = "Neujahr",
                    EnglishName = "New Year",
                    DayOfWeek = (int)new DateTime(2026, 01, 01).DayOfWeek,
                    IsWeekend = false,
                    Year = 2026,
                    CreatedAt = DateTime.UtcNow
                });

            db.SaveChanges();
        });
    }
}
