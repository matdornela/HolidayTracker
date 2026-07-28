using HolidayTracker.Core.Entities;
using HolidayTracker.Core.Interfaces;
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
    public FakeNagerDateApiClient FakeApiClient { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<HolidayTrackerDbContext>>();
            services.RemoveAll<HolidayTrackerDbContext>();
            services.RemoveAll<INagerDateApiClient>();

            services.AddDbContext<HolidayTrackerDbContext>(options =>
                options.UseInMemoryDatabase("holidays-api-tests", DatabaseRoot));
            services.AddSingleton(FakeApiClient);
            services.AddSingleton<INagerDateApiClient>(sp => sp.GetRequiredService<FakeNagerDateApiClient>());

            using var scope = services.BuildServiceProvider().CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<HolidayTrackerDbContext>();
            db.Database.EnsureCreated();
            db.Holidays.RemoveRange(db.Holidays);
            db.SaveChanges();

            db.Holidays.AddRange(
                new Holiday
                {
                    CountryCode = "US",
                    Date = new DateOnly(2026, 01, 01),
                    LocalName = "Zeta New Year", EnglishName = "Zeta New Year",
                    TypesJson = "[\"Public\"]",
                    DayOfWeek = (int)new DateTime(2026, 01, 01).DayOfWeek,
                    IsWeekend = false,
                    IsPublicHoliday = true,
                    CreatedAt = DateTime.UtcNow
                },
                new Holiday
                {
                    CountryCode = "US",
                    Date = new DateOnly(2026, 01, 01),
                    LocalName = "Alpha New Year", EnglishName = "Alpha New Year",
                    TypesJson = "[\"Public\"]",
                    DayOfWeek = (int)new DateTime(2026, 01, 01).DayOfWeek,
                    IsWeekend = false,
                    IsPublicHoliday = true,
                    CreatedAt = DateTime.UtcNow
                },
                new Holiday
                {
                    CountryCode = "US",
                    Date = new DateOnly(2026, 05, 25),
                    LocalName = "Memorial Day", EnglishName = "Memorial Day",
                    TypesJson = "[\"Public\"]",
                    DayOfWeek = (int)new DateTime(2026, 05, 25).DayOfWeek,
                    IsWeekend = false,
                    IsPublicHoliday = true,
                    CreatedAt = DateTime.UtcNow
                },
                new Holiday
                {
                    CountryCode = "US",
                    Date = new DateOnly(2026, 06, 19),
                    LocalName = "Juneteenth", EnglishName = "Juneteenth",
                    TypesJson = "[\"Public\"]",
                    DayOfWeek = (int)new DateTime(2026, 06, 19).DayOfWeek,
                    IsWeekend = false,
                    IsPublicHoliday = true,
                    CreatedAt = DateTime.UtcNow
                },
                new Holiday
                {
                    CountryCode = "US",
                    Date = new DateOnly(2026, 07, 04),
                    LocalName = "Independence Day", EnglishName = "Independence Day",
                    TypesJson = "[\"Public\"]",
                    DayOfWeek = (int)new DateTime(2026, 07, 04).DayOfWeek,
                    IsWeekend = true,
                    IsPublicHoliday = true,
                    CreatedAt = DateTime.UtcNow
                },
                new Holiday
                {
                    CountryCode = "US",
                    Date = new DateOnly(2026, 02, 02),
                    LocalName = "Bank Processing Day", EnglishName = "Bank Processing Day",
                    TypesJson = "[\"Bank\"]",
                    DayOfWeek = (int)new DateTime(2026, 02, 02).DayOfWeek,
                    IsWeekend = false,
                    IsPublicHoliday = false,
                    CreatedAt = DateTime.UtcNow
                },
                new Holiday
                {
                    CountryCode = "GB",
                    Date = new DateOnly(2026, 01, 01),
                    LocalName = "Gamma Day", EnglishName = "Gamma Day",
                    TypesJson = "[\"Public\"]",
                    DayOfWeek = (int)new DateTime(2026, 01, 01).DayOfWeek,
                    IsWeekend = false,
                    IsPublicHoliday = true,
                    CreatedAt = DateTime.UtcNow
                },
                new Holiday
                {
                    CountryCode = "GB",
                    Date = new DateOnly(2026, 01, 01),
                    LocalName = "Beta Day", EnglishName = "Beta Day",
                    TypesJson = "[\"Public\"]",
                    DayOfWeek = (int)new DateTime(2026, 01, 01).DayOfWeek,
                    IsWeekend = false,
                    IsPublicHoliday = true,
                    CreatedAt = DateTime.UtcNow
                },
                new Holiday
                {
                    CountryCode = "GB",
                    Date = new DateOnly(2026, 04, 10),
                    LocalName = "Good Friday", EnglishName = "Good Friday",
                    TypesJson = "[\"Public\"]",
                    DayOfWeek = (int)new DateTime(2026, 04, 10).DayOfWeek,
                    IsWeekend = false,
                    IsPublicHoliday = true,
                    CreatedAt = DateTime.UtcNow
                },
                new Holiday
                {
                    CountryCode = "GB",
                    Date = new DateOnly(2026, 12, 26),
                    LocalName = "Boxing Day", EnglishName = "Boxing Day",
                    TypesJson = "[\"Public\"]",
                    DayOfWeek = (int)new DateTime(2026, 12, 26).DayOfWeek,
                    IsWeekend = true,
                    IsPublicHoliday = true,
                    CreatedAt = DateTime.UtcNow
                },
                new Holiday
                {
                    CountryCode = "DE",
                    Date = new DateOnly(2026, 01, 01),
                    LocalName = "Neujahr", EnglishName = "Neujahr",
                    TypesJson = "[\"Public\"]",
                    DayOfWeek = (int)new DateTime(2026, 01, 01).DayOfWeek,
                    IsWeekend = false,
                    IsPublicHoliday = true,
                    CreatedAt = DateTime.UtcNow
                });

            db.SaveChanges();
        });
    }
}

