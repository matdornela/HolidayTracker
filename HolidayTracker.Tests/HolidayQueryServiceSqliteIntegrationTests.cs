using HolidayTracker.Core.Entities;
using HolidayTracker.Infrastructure.Data;
using HolidayTracker.Infrastructure.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace HolidayTracker.Tests;

public class HolidayQueryServiceSqliteIntegrationTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly HolidayTrackerDbContext _context;
    private readonly HolidayQueryService _service;
    private readonly IMemoryCache _cache;

    public HolidayQueryServiceSqliteIntegrationTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<HolidayTrackerDbContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new HolidayTrackerDbContext(options);
        _context.Database.EnsureCreated();

        _cache = new MemoryCache(new MemoryCacheOptions());
        _service = new HolidayQueryService(_context, _cache, new Mock<ILogger<HolidayQueryService>>().Object);
    }

    [Fact]
    public async Task GetSharedHolidaysAsync_MultipleLocalNamesPerDate_ReturnsOneRowPerSharedDate()
    {
        await _context.Holidays.AddRangeAsync(
            new Holiday
            {
                CountryCode = "US",
                Date = new DateTime(2026, 01, 01),
                LocalName = "Zeta New Year",
                EnglishName = "New Year",
                DayOfWeek = 4,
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
                DayOfWeek = 4,
                IsWeekend = false,
                Year = 2026,
                CreatedAt = DateTime.UtcNow
            },
            new Holiday
            {
                CountryCode = "GB",
                Date = new DateTime(2026, 01, 01),
                LocalName = "Gamma Day",
                EnglishName = "New Year",
                DayOfWeek = 4,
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
                DayOfWeek = 4,
                IsWeekend = false,
                Year = 2026,
                CreatedAt = DateTime.UtcNow
            });

        await _context.SaveChangesAsync();

        var shared = (await _service.GetSharedHolidaysAsync(2026, "US", "GB")).ToList();

        Assert.Single(shared);
        Assert.Equal(new DateTime(2026, 01, 01), shared[0].Date);
        Assert.Equal("Alpha New Year", shared[0].FirstLocalNameCountry);
        Assert.Equal("Beta Day", shared[0].SecondLocalNameCountry);
    }

    [Fact]
    public async Task GetWeekdayHolidayCountAsync_DeduplicatesByDate_NotByName()
    {
        await _context.Holidays.AddRangeAsync(
            new Holiday
            {
                CountryCode = "US",
                Date = new DateTime(2026, 01, 01),
                LocalName = "New Year",
                EnglishName = "New Year",
                DayOfWeek = 4,
                IsWeekend = false,
                Year = 2026,
                CreatedAt = DateTime.UtcNow
            },
            new Holiday
            {
                CountryCode = "US",
                Date = new DateTime(2026, 01, 01),
                LocalName = "New Year Alt",
                EnglishName = "New Year",
                DayOfWeek = 4,
                IsWeekend = false,
                Year = 2026,
                CreatedAt = DateTime.UtcNow
            },
            new Holiday
            {
                CountryCode = "US",
                Date = new DateTime(2026, 01, 03),
                LocalName = "Weekend Holiday",
                EnglishName = "Weekend",
                DayOfWeek = 6,
                IsWeekend = true,
                Year = 2026,
                CreatedAt = DateTime.UtcNow
            },
            new Holiday
            {
                CountryCode = "GB",
                Date = new DateTime(2026, 04, 10),
                LocalName = "Good Friday",
                EnglishName = "Good Friday",
                DayOfWeek = 5,
                IsWeekend = false,
                Year = 2026,
                CreatedAt = DateTime.UtcNow
            });

        await _context.SaveChangesAsync();

        var counts = (await _service.GetWeekdayHolidayCountAsync(2026, new[] { "US", "GB" }))
            .ToDictionary(x => x.CountryCode, x => x.Count);

        Assert.Equal(1, counts["US"]);
        Assert.Equal(1, counts["GB"]);
    }

    public void Dispose()
    {
        _cache.Dispose();
        _context.Dispose();
        _connection.Dispose();
    }
}
