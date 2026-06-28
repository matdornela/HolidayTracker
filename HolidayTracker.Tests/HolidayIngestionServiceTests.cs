using Xunit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using System.Net;
using HolidayTracker.Infrastructure.Data;
using HolidayTracker.Infrastructure.Services;
using HolidayTracker.Core.Interfaces;
using HolidayTracker.Core.DTOs;
using HolidayTracker.Core.Entities;
using HolidayTracker.Core.Options;

namespace HolidayTracker.Tests;

public class HolidayIngestionServiceTests : IDisposable
{
    private readonly HolidayTrackerDbContext _context;
    private readonly Mock<INagerDateApiClient> _apiClientMock;
    private readonly Mock<ILogger<HolidayIngestionService>> _loggerMock;
    private readonly Mock<HolidayQueryService> _queryServiceMock;
    private readonly HolidayIngestionService _service;

    public HolidayIngestionServiceTests()
    {
        var options = new DbContextOptionsBuilder<HolidayTrackerDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new HolidayTrackerDbContext(options);
        _apiClientMock = new Mock<INagerDateApiClient>();
        _loggerMock = new Mock<ILogger<HolidayIngestionService>>();
        _queryServiceMock = new Mock<HolidayQueryService>(
            _context, 
            new Microsoft.Extensions.Caching.Memory.MemoryCache(new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions()),
            new Mock<ILogger<HolidayQueryService>>().Object);

        var ingestionOptions = Options.Create(new IngestionOptions());

        _service = new HolidayIngestionService(
            _apiClientMock.Object,
            _context,
            _loggerMock.Object,
            _queryServiceMock.Object,
            ingestionOptions);
    }

    [Fact]
    public async Task IngestHolidaysAsync_WithNewData_SavesHolidaysToDatabase()
    {
        // Arrange
        var countryCode = "US";
        var year = DateTime.UtcNow.Year;
        var apiResponse = new[]
        {
            new NagerDateApiResponse { date = new DateTime(year, 01, 01), name = "New Year", localName = "New Year" },
            new NagerDateApiResponse { date = new DateTime(year, 07, 04), name = "Independence Day", localName = "Independence Day" }
        };

        _apiClientMock
            .Setup(x => x.GetHolidaysAsync(countryCode, year, It.IsAny<CancellationToken>()))
            .ReturnsAsync(apiResponse);

        // Act
        await _service.IngestHolidaysAsync(new[] { countryCode });

        // Assert
        var savedHolidays = _context.Holidays.Where(h => h.CountryCode == countryCode && h.Year == year).ToList();
        Assert.Equal(2, savedHolidays.Count);
        Assert.Equal("New Year", savedHolidays[0].EnglishName);
        Assert.Equal("Independence Day", savedHolidays[1].EnglishName);
    }

    [Fact]
    public async Task IngestHolidaysAsync_PreCalculatesWeekendFlag()
    {
        // Arrange
        var countryCode = "US";
        var year = DateTime.UtcNow.Year;
        var apiResponse = new[]
        {
            new NagerDateApiResponse { date = new DateTime(year, 01, 01), name = "New Year", localName = "New Year" }, // Thursday
            new NagerDateApiResponse { date = new DateTime(year, 01, 02), name = "Day off", localName = "Day off" } // Friday
        };

        _apiClientMock
            .Setup(x => x.GetHolidaysAsync(countryCode, year, It.IsAny<CancellationToken>()))
            .ReturnsAsync(apiResponse);

        // Act
        await _service.IngestHolidaysAsync(new[] { countryCode });

        // Assert
        var savedHolidays = _context.Holidays.Where(h => h.CountryCode == countryCode && h.Year == year).ToList();
        Assert.NotNull(savedHolidays);
        foreach (var holiday in savedHolidays)
        {
            Assert.NotEqual(0, holiday.DayOfWeek);
            // Verify IsWeekend is correctly set
            bool expectedIsWeekend = holiday.DayOfWeek == 0 || holiday.DayOfWeek == 6;
            Assert.Equal(expectedIsWeekend, holiday.IsWeekend);
        }
    }

    [Fact]
    public async Task IngestHolidaysAsync_IngestsRollingWindow()
    {
        // Arrange
        var currentYear = DateTime.UtcNow.Year;
        var countryCode = "US";
        
        _apiClientMock
            .Setup(x => x.GetHolidaysAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] 
            { 
                new NagerDateApiResponse { date = new DateTime(2024, 01, 01), name = "New Year", localName = "New Year" }
            });

        // Act
        await _service.IngestHolidaysAsync(new[] { countryCode });

        // Assert
        var rollingWindow = new IngestionOptions();
        var startYear = currentYear - rollingWindow.RollingYearsPast;
        var endYear = currentYear + rollingWindow.RollingYearsFuture;

        for (var year = startYear; year <= endYear; year++)
        {
            _apiClientMock.Verify(
                x => x.GetHolidaysAsync(countryCode, year, It.IsAny<CancellationToken>()),
                Times.Once);
        }
        _apiClientMock.Verify(
            x => x.GetHolidaysAsync(countryCode, It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Exactly(rollingWindow.RollingYearsPast + rollingWindow.RollingYearsFuture + 1));
    }

    [Fact]
    public async Task IngestHolidaysAsync_InvalidatesCacheAfterIngestion()
    {
        // Arrange
        var countryCode = "US";
        var year = DateTime.UtcNow.Year;
        var apiResponse = new[]
        {
            new NagerDateApiResponse { date = new DateTime(year, 01, 01), name = "New Year", localName = "New Year" }
        };

        _apiClientMock
            .Setup(x => x.GetHolidaysAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(apiResponse);

        // Act
        await _service.IngestHolidaysAsync(new[] { countryCode });

        // Assert
        _queryServiceMock.Verify(
            x => x.InvalidateCache(It.IsAny<string>()),
            Times.AtLeast(1),
            "Cache should be invalidated after ingestion");
    }

    [Fact]
    public async Task IngestHolidaysAsync_HandleMultipleCountryCodes()
    {
        // Arrange
        var countryCodes = new[] { "US", "GB" };
        var year = DateTime.UtcNow.Year;
        
        _apiClientMock
            .Setup(x => x.GetHolidaysAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] 
            { 
                new NagerDateApiResponse { date = new DateTime(year, 01, 01), name = "New Year", localName = "New Year" }
            });

        // Act
        await _service.IngestHolidaysAsync(countryCodes);

        // Assert
        var usHolidays = _context.Holidays.Where(h => h.CountryCode == "US").ToList();
        var gbHolidays = _context.Holidays.Where(h => h.CountryCode == "GB").ToList();
        
        Assert.NotEmpty(usHolidays);
        Assert.NotEmpty(gbHolidays);
    }

    [Fact]
    public async Task IngestHolidaysForYearsAsync_SkipsDuplicateHolidays_WhenAlreadyExist()
    {
        // Arrange
        var countryCode = "US";
        var year = DateTime.UtcNow.Year;
        
        // Pre-insert a holiday that matches what API will return
        var existingHoliday = new Holiday
        {
            CountryCode = countryCode,
            Date = new DateTime(year, 01, 01),
            LocalName = "New Year",
            EnglishName = "New Year",
            Year = year,
            DayOfWeek = 4,
            IsWeekend = false,
            CreatedAt = DateTime.UtcNow
        };
        await _context.Holidays.AddAsync(existingHoliday);
        await _context.SaveChangesAsync();

        var initialCount = _context.Holidays.Count(h => h.CountryCode == countryCode && h.Year == year);

        // Setup API to return the same holiday
        var apiResponse = new[]
        {
            new NagerDateApiResponse { date = new DateTime(year, 01, 01), name = "New Year", localName = "New Year" }
        };
        _apiClientMock
            .Setup(x => x.GetHolidaysAsync(countryCode, year, It.IsAny<CancellationToken>()))
            .ReturnsAsync(apiResponse);

        // Act
        await _service.IngestHolidaysForYearsAsync(new[] { countryCode }, new[] { year });

        // Assert
        var finalCount = _context.Holidays.Count(h => h.CountryCode == countryCode && h.Year == year);
        Assert.Equal(initialCount, finalCount);
    }

    [Fact]
    public async Task IngestHolidaysForYearsAsync_DeduplicatesDuplicateRowsWithinApiPayload()
    {
        // Arrange
        var countryCode = "PE";
        var year = 1983;
        var date = new DateTime(year, 03, 31);

        _apiClientMock
            .Setup(x => x.GetHolidaysAsync(countryCode, year, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new NagerDateApiResponse { date = date, name = "Maundy Thursday", localName = "Jueves Santo" },
                new NagerDateApiResponse { date = date, name = "Maundy Thursday", localName = "Jueves Santo" }
            });

        // Act
        await _service.IngestHolidaysForYearsAsync(new[] { countryCode }, new[] { year });

        // Assert
        var saved = _context.Holidays
            .Where(h => h.CountryCode == countryCode && h.Year == year)
            .ToList();

        Assert.Single(saved);
        Assert.Equal("Jueves Santo", saved[0].LocalName);
    }

    [Fact]
    public async Task BackfillSliceAsync_EnforcesMaximumYear_DoesNotProcessBeyond2070()
    {
        // Arrange
        var service = new HolidayIngestionService(
            _apiClientMock.Object,
            _context,
            _loggerMock.Object,
            _queryServiceMock.Object,
            Options.Create(new IngestionOptions
            {
                BackfillEnabled = true,
                MaximumYear = 2070,
                MinimumYear = 1980,
                BackfillCountriesPerRun = 1,
                BackfillYearsPerRun = 5,
                DelayBetweenCallsMs = 0
            }));

        var checkpoint = new HolidayIngestionCheckpoint
        {
            CountryCode = "US",
            NextYearToIngest = 2069,
            UpdatedAt = DateTime.UtcNow
        };
        await _context.HolidayIngestionCheckpoints.AddAsync(checkpoint);
        await _context.SaveChangesAsync();

        _apiClientMock
            .Setup(x => x.GetHolidaysAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] 
            { 
                new NagerDateApiResponse { date = new DateTime(2069, 01, 01), name = "New Year", localName = "New Year" }
            });

        // Act
        await service.BackfillSliceAsync();

        // Assert
        var updatedCheckpoint = await _context.HolidayIngestionCheckpoints
            .FirstAsync(x => x.CountryCode == "US");
        
        // NextYearToIngest should be at most 2071 (2070 + 1), indicating it processed up to 2070
        Assert.True(updatedCheckpoint.NextYearToIngest <= 2071, 
            $"Checkpoint NextYearToIngest should not exceed 2071 but was {updatedCheckpoint.NextYearToIngest}");
    }

    [Fact]
    public async Task IngestHolidaysForYearsAsync_ContinuesForOtherCountries_WhenCountryIsNoLongerSupported()
    {
        // Arrange
        var year = DateTime.UtcNow.Year;
        var countryCodes = new[] { "US", "GB" };

        _apiClientMock
            .Setup(x => x.GetHolidaysAsync("US", year, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Not found", null, HttpStatusCode.NotFound));

        _apiClientMock
            .Setup(x => x.GetHolidaysAsync("GB", year, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new NagerDateApiResponse
                {
                    date = new DateTime(year, 01, 01),
                    name = "New Year",
                    localName = "New Year"
                }
            });

        // Act
        await _service.IngestHolidaysForYearsAsync(countryCodes, new[] { year });

        // Assert
        var usCount = _context.Holidays.Count(h => h.CountryCode == "US" && h.Year == year);
        var gbCount = _context.Holidays.Count(h => h.CountryCode == "GB" && h.Year == year);

        Assert.Equal(0, usCount);
        Assert.Equal(1, gbCount);
    }

    [Fact]
    public async Task BackfillSliceAsync_WhenDisabled_DoesNotCallApiOrWriteCheckpoints()
    {
        // Arrange
        var service = new HolidayIngestionService(
            _apiClientMock.Object,
            _context,
            _loggerMock.Object,
            _queryServiceMock.Object,
            Options.Create(new IngestionOptions
            {
                BackfillEnabled = false,
                MinimumYear = 1980,
                MaximumYear = 2070
            }));

        // Act
        await service.BackfillSliceAsync();

        // Assert
        _apiClientMock.Verify(
            x => x.GetHolidaysAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
        Assert.Empty(_context.HolidayIngestionCheckpoints);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }
}
