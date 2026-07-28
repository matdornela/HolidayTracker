using HolidayTracker.Core.Entities;
using HolidayTracker.Infrastructure.Data;
using HolidayTracker.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using System.Diagnostics;
using System.Text.Json;
using Xunit;

namespace HolidayTracker.Tests;

[Trait("Category", TestCategories.Integration)]
public class HolidayQueryServiceSqlServerIntegrationTests
{
    private const string ConnectionStringEnvVar = "HOLIDAYTRACKER_SQLSERVER_TEST_CONNECTION";

    [Fact]
    public async Task GetWeekdayHolidayCountAsync_LargeDataset_CompletesWithinBudget()
    {
        var connectionString = GetConnectionStringOrSkipIfNotConfigured();
        if (connectionString is null)
        {
            return;
        }

        var options = new DbContextOptionsBuilder<HolidayTrackerDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        await using var context = new HolidayTrackerDbContext(options);
        await context.Database.EnsureDeletedAsync();
        await context.Database.EnsureCreatedAsync();

        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = CreateService(context, cache);

        const int year = 2026;
        var rows = CreateWeekdayLeaderboardRows(
            year,
            numberOfDays: 365,
            includeGermanyAlternatingPublicRows: false);

        await context.Holidays.AddRangeAsync(rows);
        await context.SaveChangesAsync();

        var stopwatch = Stopwatch.StartNew();
        var counts = (await service.GetWeekdayHolidayCountAsync(year, new[] { "US", "GB" })).ToList();
        stopwatch.Stop();

        Assert.Equal(2, counts.Count);
        Assert.True(stopwatch.ElapsedMilliseconds < 3000, $"Expected query under 3s, actual {stopwatch.ElapsedMilliseconds}ms");
    }

    [Fact]
    public async Task GetSharedHolidaysAsync_WithDuplicates_ReturnsDeterministicNames()
    {
        var connectionString = GetConnectionStringOrSkipIfNotConfigured();
        if (connectionString is null)
        {
            return;
        }

        var options = new DbContextOptionsBuilder<HolidayTrackerDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        await using var context = new HolidayTrackerDbContext(options);
        await context.Database.EnsureDeletedAsync();
        await context.Database.EnsureCreatedAsync();

        await context.Holidays.AddRangeAsync(CreateSharedHolidayDuplicateNameRows(2026));

        await context.SaveChangesAsync();

        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = CreateService(context, cache);

        var shared = (await service.GetSharedHolidaysAsync(2026, "US", "GB")).ToList();

        Assert.Single(shared);
        Assert.Equal("Alpha New Year", shared[0].FirstLocalNameCountry);
        Assert.Equal("Beta Day", shared[0].SecondLocalNameCountry);
    }

    private static string? GetConnectionStringOrSkipIfNotConfigured()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionStringEnvVar);
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            return connectionString;
        }

        var isCi = string.Equals(Environment.GetEnvironmentVariable("CI"), "true", StringComparison.OrdinalIgnoreCase);
        if (isCi)
        {
            Assert.Fail($"Environment variable '{ConnectionStringEnvVar}' is required for SQL Server integration tests in CI.");
        }

        return null;
    }

    private static HolidayQueryService CreateService(HolidayTrackerDbContext context, IMemoryCache cache)
    {
        return new HolidayQueryService(context, cache, NullLogger<HolidayQueryService>.Instance);
    }

    private static IReadOnlyList<Holiday> CreateSharedHolidayDuplicateNameRows(int year = 2026)
    {
        return
        [
            CreateHoliday("US", new DateOnly(year, 1, 1), "Zeta New Year", "Zeta New Year", isPublicHoliday: true),
            CreateHoliday("US", new DateOnly(year, 1, 1), "Alpha New Year", "Alpha New Year", isPublicHoliday: true),
            CreateHoliday("GB", new DateOnly(year, 1, 1), "Gamma Day", "Gamma Day", isPublicHoliday: true),
            CreateHoliday("GB", new DateOnly(year, 1, 1), "Beta Day", "Beta Day", isPublicHoliday: true)
        ];
    }

    private static List<Holiday> CreateWeekdayLeaderboardRows(int year, int numberOfDays, bool includeGermanyAlternatingPublicRows)
    {
        var rows = new List<Holiday>();

        for (var day = 1; day <= numberOfDays; day++)
        {
            var date = new DateOnly(year, 1, 1).AddDays(day - 1);

            rows.Add(CreateHoliday(
                "US",
                date,
                $"US Holiday {day}",
                $"US Holiday {day}",
                isPublicHoliday: true));

            rows.Add(CreateHoliday(
                "GB",
                date,
                $"GB Holiday {day}",
                $"GB Holiday {day}",
                isPublicHoliday: true));

            if (!includeGermanyAlternatingPublicRows)
            {
                continue;
            }

            var deIsPublic = day % 2 == 0;
            rows.Add(CreateHoliday(
                "DE",
                date,
                $"DE Holiday {day}",
                $"DE Holiday {day}",
                types: [deIsPublic ? "Public" : "Bank"],
                isPublicHoliday: deIsPublic));
        }

        return rows;
    }

    private static Holiday CreateHoliday(
        string countryCode,
        DateOnly date,
        string localName,
        string englishName,
        IReadOnlyList<string>? types = null,
        bool isPublicHoliday = false)
    {
        var resolvedTypes = types ?? ["Public"];
        return new Holiday
        {
            CountryCode = countryCode,
            Date = date,
            LocalName = localName,
            EnglishName = englishName,
            DayOfWeek = (int)date.DayOfWeek,
            IsWeekend = date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday,
            IsPublicHoliday = isPublicHoliday,
            TypesJson = JsonSerializer.Serialize(resolvedTypes),
            CreatedAt = DateTime.UtcNow
        };
    }
}
