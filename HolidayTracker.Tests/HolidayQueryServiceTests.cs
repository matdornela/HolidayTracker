using Xunit;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Moq;
using HolidayTracker.Infrastructure.Data;
using HolidayTracker.Infrastructure.Services;
using HolidayTracker.Core.Entities;

namespace HolidayTracker.Tests;

[Trait("Category", TestCategories.Integration)]
public class HolidayQueryServiceTests : IDisposable
{
    private readonly HolidayTrackerDbContext _context;
    private readonly IMemoryCache _cache;
    private readonly Mock<ILogger<HolidayQueryService>> _loggerMock;
    private readonly HolidayQueryService _service;

    public HolidayQueryServiceTests()
    {
        // Setup InMemory DbContext
        var options = new DbContextOptionsBuilder<HolidayTrackerDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new HolidayTrackerDbContext(options);
        _cache = new MemoryCache(new MemoryCacheOptions());
        _loggerMock = new Mock<ILogger<HolidayQueryService>>();

        _service = new HolidayQueryService(_context, _cache, _loggerMock.Object);
    }

    [Fact]
    public async Task GetLast3HolidaysAsync_WithValidCountry_ReturnsLast3Holidays()
    {
        // Arrange
        var countryCode = "US";
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var holidays = new[]
        {
            new Holiday { CountryCode = countryCode, Date = today.AddDays(-1), LocalName = "Yesterday Holiday", EnglishName = "Yesterday Holiday", DayOfWeek = (int)today.AddDays(-1).DayOfWeek, IsWeekend = false, CreatedAt = DateTime.UtcNow },
            new Holiday { CountryCode = countryCode, Date = today.AddDays(-7), LocalName = "Last Week Holiday", EnglishName = "Last Week Holiday", DayOfWeek = (int)today.AddDays(-7).DayOfWeek, IsWeekend = false, CreatedAt = DateTime.UtcNow },
            new Holiday { CountryCode = countryCode, Date = today.AddDays(-14), LocalName = "Two Weeks Holiday", EnglishName = "Two Weeks Holiday", DayOfWeek = (int)today.AddDays(-14).DayOfWeek, IsWeekend = false, CreatedAt = DateTime.UtcNow },
            new Holiday { CountryCode = countryCode, Date = today.AddDays(-21), LocalName = "Three Weeks Holiday", EnglishName = "Three Weeks Holiday", DayOfWeek = (int)today.AddDays(-21).DayOfWeek, IsWeekend = false, CreatedAt = DateTime.UtcNow },
            new Holiday { CountryCode = countryCode, Date = today.AddDays(1), LocalName = "Future Holiday", EnglishName = "Future Holiday", DayOfWeek = (int)today.AddDays(1).DayOfWeek, IsWeekend = false, CreatedAt = DateTime.UtcNow },
        };

        await _context.Holidays.AddRangeAsync(holidays);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetLast3HolidaysAsync(countryCode);

        // Assert
        Assert.NotNull(result);
        var resultList = result.ToList();
        Assert.Equal(3, resultList.Count);
        Assert.Equal("Yesterday Holiday", resultList[0].Name);
        Assert.Equal("Last Week Holiday", resultList[1].Name);
        Assert.Equal("Two Weeks Holiday", resultList[2].Name);
        Assert.DoesNotContain(resultList, holiday => holiday.Name == "Future Holiday");
    }

    [Fact]
    public async Task GetLast3HolidaysAsync_WithNoData_ReturnsEmptyList()
    {
        // Act
        var result = await _service.GetLast3HolidaysAsync("XX");

        // Assert
        Assert.NotNull(result);
        Assert.Empty(result);
    }

    [Fact]
    public async Task GetSharedHolidaysAsync_ReturnsDatesInBothCountries()
    {
        // Arrange
        var sharedDate = new DateOnly(2026, 01, 01);
        var holidays = new[]
        {
            // Shared holiday
            new Holiday { CountryCode = "US", Date = sharedDate, LocalName = "New Year", EnglishName = "New Year", DayOfWeek = 4, IsWeekend = false, CreatedAt = DateTime.UtcNow },
            new Holiday { CountryCode = "GB", Date = sharedDate, LocalName = "New Year's Day", EnglishName = "New Year's Day", DayOfWeek = 4, IsWeekend = false, CreatedAt = DateTime.UtcNow },
            // Non-shared
            new Holiday { CountryCode = "US", Date = new DateOnly(2026, 07, 04), LocalName = "Independence Day", EnglishName = "Independence Day", DayOfWeek = 6, IsWeekend = true, CreatedAt = DateTime.UtcNow },
            new Holiday { CountryCode = "GB", Date = new DateOnly(2026, 12, 25), LocalName = "Christmas", EnglishName = "Christmas", DayOfWeek = 5, IsWeekend = true, CreatedAt = DateTime.UtcNow },
        };

        await _context.Holidays.AddRangeAsync(holidays);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetSharedHolidaysAsync(2026, "US", "GB");

        // Assert
        Assert.NotNull(result);
        var resultList = result.ToList();
        Assert.Single(resultList);
        Assert.Equal(sharedDate, resultList[0].Date);
        Assert.Equal("New Year", resultList[0].FirstLocalNameCountry);
        Assert.Equal("New Year's Day", resultList[0].SecondLocalNameCountry);
    }

    [Fact]
    public async Task GetSharedHolidaysAsync_WithNoCommonDates_ReturnsEmpty()
    {
        // Arrange
        var holidays = new[]
        {
            new Holiday { CountryCode = "US", Date = new DateOnly(2026, 07, 04), LocalName = "Independence Day", EnglishName = "Independence Day", DayOfWeek = 6, IsWeekend = true, CreatedAt = DateTime.UtcNow },
            new Holiday { CountryCode = "GB", Date = new DateOnly(2026, 12, 25), LocalName = "Christmas", EnglishName = "Christmas", DayOfWeek = 5, IsWeekend = true, CreatedAt = DateTime.UtcNow },
        };

        await _context.Holidays.AddRangeAsync(holidays);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetSharedHolidaysAsync(2026, "US", "GB");

        // Assert
        Assert.NotNull(result);
        Assert.Empty(result);
    }

    [Fact]
    public async Task GetLast3HolidaysAsync_UsesCacheOnSecondCall()
    {
        // Arrange
        var countryCode = "US";
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var holiday = new Holiday 
        { 
            CountryCode = countryCode, 
            Date = today.AddDays(-1), 
            LocalName = "Christmas", EnglishName = "Christmas",  
            DayOfWeek = (int)today.AddDays(-1).DayOfWeek, 
            IsWeekend = true, 
            CreatedAt = DateTime.UtcNow 
        };
        await _context.Holidays.AddAsync(holiday);
        await _context.SaveChangesAsync();

        // Act - First call
        var result1 = await _service.GetLast3HolidaysAsync(countryCode);
        
        // Remove data to verify cache is used
        _context.Holidays.RemoveRange(_context.Holidays);
        await _context.SaveChangesAsync();

        // Act - Second call
        var result2 = await _service.GetLast3HolidaysAsync(countryCode);

        // Assert
        Assert.NotEmpty(result1);
        Assert.NotEmpty(result2);
        Assert.Equal(result1.First().Name, result2.First().Name);
    }

    [Fact]
    public async Task InvalidateCache_RemovesWeekdayHolidayCountCache_ForAffectedCountry()
    {
        // Arrange
        const int year = 2026;
        await _context.Holidays.AddRangeAsync(
            new Holiday
            {
                CountryCode = "US",
                Date = new DateOnly(year, 01, 01),
                LocalName = "New Year", EnglishName = "New Year",
                TypesJson = Serializetypes("Public"),
                DayOfWeek = 4,
                IsWeekend = false,
                IsPublicHoliday = true,
                CreatedAt = DateTime.UtcNow
            },
            new Holiday
            {
                CountryCode = "GB",
                Date = new DateOnly(year, 01, 01),
                LocalName = "New Year", EnglishName = "New Year",
                TypesJson = Serializetypes("Public"),
                DayOfWeek = 4,
                IsWeekend = false,
                IsPublicHoliday = true,
                CreatedAt = DateTime.UtcNow
            });
        await _context.SaveChangesAsync();

        var first = (await _service.GetWeekdayHolidayCountAsync(year, new[] { "US", "GB" }))
            .ToDictionary(x => x.CountryCode, x => x.Count);

        await _context.Holidays.AddAsync(new Holiday
        {
            CountryCode = "US",
            Date = new DateOnly(year, 02, 01),
            LocalName = "US Added Holiday", EnglishName = "US Added Holiday",
            TypesJson = Serializetypes("public"),
            DayOfWeek = 1,
            IsWeekend = false,
            IsPublicHoliday = true,
            CreatedAt = DateTime.UtcNow
        });
        await _context.SaveChangesAsync();

        // Act
        _service.InvalidateCache("US");

        var second = (await _service.GetWeekdayHolidayCountAsync(year, new[] { "US", "GB" }))
            .ToDictionary(x => x.CountryCode, x => x.Count);

        // Assert
        Assert.Equal(1, first["US"]);
        Assert.Equal(2, second["US"]);
        Assert.Equal(1, second["GB"]);
    }

    [Fact]
    public async Task GetWeekdayHolidayCountAsync_ExcludesNonPublicHolidays()
    {
        // Arrange
        const int year = 2026;
        await _context.Holidays.AddRangeAsync(
            new Holiday
            {
                CountryCode = "US",
                Date = new DateOnly(year, 01, 01),
                LocalName = "New Year", EnglishName = "New Year",
                TypesJson = Serializetypes("Public"),
                DayOfWeek = 4,
                IsWeekend = false,
                IsPublicHoliday = true,
                CreatedAt = DateTime.UtcNow
            },
            new Holiday
            {
                CountryCode = "US",
                Date = new DateOnly(year, 02, 02),
                LocalName = "Bank Day", EnglishName = "Bank Day",
                TypesJson = Serializetypes("Bank"),
                DayOfWeek = 1,
                IsWeekend = false,
                IsPublicHoliday = false,
                CreatedAt = DateTime.UtcNow
            });
        await _context.SaveChangesAsync();

        // Act
        var result = (await _service.GetWeekdayHolidayCountAsync(year, new[] { "US" })).ToList();

        // Assert
        Assert.Single(result);
        Assert.Equal("US", result[0].CountryCode);
        Assert.Equal(1, result[0].Count);
    }

    [Fact]
    public async Task InvalidateCache_RemovesSharedHolidayCache_ForAffectedCountry()
    {
        // Arrange
        const int year = 2026;
        var firstSharedDate = new DateOnly(year, 01, 01);
        await _context.Holidays.AddRangeAsync(
            new Holiday
            {
                CountryCode = "US",
                Date = firstSharedDate,
                LocalName = "New Year", EnglishName = "New Year",
                DayOfWeek = 4,
                IsWeekend = false,
                CreatedAt = DateTime.UtcNow
            },
            new Holiday
            {
                CountryCode = "GB",
                Date = firstSharedDate,
                LocalName = "New Year's Day", EnglishName = "New Year's Day",
                DayOfWeek = 4,
                IsWeekend = false,
                CreatedAt = DateTime.UtcNow
            });
        await _context.SaveChangesAsync();

        var first = (await _service.GetSharedHolidaysAsync(year, "US", "GB")).ToList();

        var secondSharedDate = new DateOnly(year, 03, 17);
        await _context.Holidays.AddRangeAsync(
            new Holiday
            {
                CountryCode = "US",
                Date = secondSharedDate,
                LocalName = "Spring Holiday", EnglishName = "Spring Holiday",
                DayOfWeek = 2,
                IsWeekend = false,
                CreatedAt = DateTime.UtcNow
            },
            new Holiday
            {
                CountryCode = "GB",
                Date = secondSharedDate,
                LocalName = "Spring Holiday UK", EnglishName = "Spring Holiday UK",
                DayOfWeek = 2,
                IsWeekend = false,
                CreatedAt = DateTime.UtcNow
            });
        await _context.SaveChangesAsync();

        // Act
        _service.InvalidateCache("US");

        var second = (await _service.GetSharedHolidaysAsync(year, "US", "GB")).ToList();

        // Assert
        Assert.Single(first);
        Assert.Equal(2, second.Count);
        Assert.Contains(second, x => x.Date == secondSharedDate);
    }

    public void Dispose()
    {
        _context?.Dispose();
        _cache?.Dispose();
    }

    private static string Serializetypes(params string[] types)
    {
        return JsonSerializer.Serialize(types);
    }
}






