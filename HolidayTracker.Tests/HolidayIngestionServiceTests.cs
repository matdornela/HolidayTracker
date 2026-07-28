using Xunit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using System.Net;
using System.Text.Json;
using HolidayTracker.Infrastructure.Data;
using HolidayTracker.Infrastructure.Services;
using HolidayTracker.Core.Interfaces;
using HolidayTracker.Core.DTOs;
using HolidayTracker.Core.Entities;
using HolidayTracker.Core.Constants;
using HolidayTracker.Core.Options;

namespace HolidayTracker.Tests;

[Trait("Category", TestCategories.Integration)]
public class HolidayIngestionServiceTests : IDisposable
{
    private readonly HolidayTrackerDbContext _context;
    private readonly FakeNagerDateApiClient _fakeApiClient;
    private readonly Mock<ILogger<HolidayIngestionService>> _loggerMock;
    private readonly Mock<HolidayQueryService> _queryServiceMock;
    private readonly HolidayIngestionService _service;

    public HolidayIngestionServiceTests()
    {
        var options = new DbContextOptionsBuilder<HolidayTrackerDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new HolidayTrackerDbContext(options);
        _fakeApiClient = new FakeNagerDateApiClient();
        _loggerMock = new Mock<ILogger<HolidayIngestionService>>();
        _queryServiceMock = new Mock<HolidayQueryService>(
            _context, 
            new Microsoft.Extensions.Caching.Memory.MemoryCache(new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions()),
            new Mock<ILogger<HolidayQueryService>>().Object);

        var ingestionOptions = Options.Create(new IngestionOptions());

        _service = new HolidayIngestionService(
            _fakeApiClient,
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
            new NagerDateApiResponse { date = new DateOnly(year, 01, 01), name = "New Year", localName = "New Year", types = new List<string> { "Public" } },
            new NagerDateApiResponse { date = new DateOnly(year, 07, 04), name = "Independence Day", localName = "Independence Day", types = new List<string> { "Public" } }
        };

        _fakeApiClient.SetupResponse(countryCode, year, apiResponse);

        // Act
        await _service.IngestHolidaysAsync(new[] { countryCode });

        // Assert
        var savedHolidays = GetHolidaysForYear(countryCode, year).ToList();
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
            new NagerDateApiResponse { date = new DateOnly(year, 01, 01), name = "New Year", localName = "New Year", types = new List<string> { "Public" } }, // Thursday
            new NagerDateApiResponse { date = new DateOnly(year, 01, 02), name = "Day off", localName = "Day off", types = new List<string> { "Public" } } // Friday
        };

        _fakeApiClient.SetupResponse(countryCode, year, apiResponse);

        // Act
        await _service.IngestHolidaysAsync(new[] { countryCode });

        // Assert
        var savedHolidays = GetHolidaysForYear(countryCode, year).ToList();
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
        
        _fakeApiClient.SetDefaultResponse(new[]
        {
            new NagerDateApiResponse { date = new DateOnly(2024, 01, 01), name = "New Year", localName = "New Year", types = new List<string> { "Public" } }
        });

        // Act
        await _service.IngestHolidaysAsync(new[] { countryCode });

        // Assert
        var rollingWindow = new IngestionOptions();
        var startYear = currentYear - rollingWindow.RollingYearsPast;
        var endYear = currentYear + rollingWindow.RollingYearsFuture;

        for (var year = startYear; year <= endYear; year++)
        {
            var callCountForYear = _fakeApiClient.Calls.Count(c => c.CountryCode == countryCode && c.Year == year);
            Assert.Equal(1, callCountForYear);
        }
        var expectedTotalCalls = rollingWindow.RollingYearsPast + rollingWindow.RollingYearsFuture + 1;
        var actualTotalCalls = _fakeApiClient.Calls.Count(c => c.CountryCode == countryCode);
        Assert.Equal(expectedTotalCalls, actualTotalCalls);
    }

    [Fact]
    public async Task IngestHolidaysAsync_InvalidatesCacheAfterIngestion()
    {
        // Arrange
        var countryCode = "US";
        var year = DateTime.UtcNow.Year;
        var apiResponse = new[]
        {
            new NagerDateApiResponse { date = new DateOnly(year, 01, 01), name = "New Year", localName = "New Year", types = new List<string> { "Public" } }
        };

        _fakeApiClient.SetDefaultResponse(apiResponse);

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
        
        _fakeApiClient.SetDefaultResponse(new[]
        {
            new NagerDateApiResponse { date = new DateOnly(year, 01, 01), name = "New Year", localName = "New Year", types = new List<string> { "Public" } }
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
            Date = new DateOnly(year, 01, 01),
            LocalName = "New Year", EnglishName = "New Year",
            DayOfWeek = 4,
            IsWeekend = false,
            CreatedAt = DateTime.UtcNow
        };
        await _context.Holidays.AddAsync(existingHoliday);
        await _context.SaveChangesAsync();

        var initialCount = GetHolidaysForYear(countryCode, year).Count();

        // Setup API to return the same holiday
        var apiResponse = new[]
        {
            new NagerDateApiResponse { date = new DateOnly(year, 01, 01), name = "New Year", localName = "New Year", types = new List<string> { "Public" } }
        };
        _fakeApiClient.SetupResponse(countryCode, year, apiResponse);

        // Act
        await _service.IngestHolidaysForYearsAsync(new[] { countryCode }, new[] { year });

        // Assert
        var finalCount = GetHolidaysForYear(countryCode, year).Count();
        Assert.Equal(initialCount, finalCount);
    }

    [Fact]
    public async Task IngestHolidaysForYearsAsync_DeduplicatesDuplicateRowsWithinApiPayload()
    {
        // Arrange
        var countryCode = "PE";
        var year = 1983;
        var date = new DateOnly(year, 03, 31);

        _fakeApiClient.SetupResponse(countryCode, year, new[]
        {
            new NagerDateApiResponse { date = date, name = "Maundy Thursday", localName = "Maundy Thursday", types = new List<string> { "Public" } },
            new NagerDateApiResponse { date = date, name = "Maundy Thursday", localName = "Maundy Thursday", types = new List<string> { "Public" } }
        });

        // Act
        await _service.IngestHolidaysForYearsAsync(new[] { countryCode }, new[] { year });

        // Assert
        var saved = _context.Holidays
            .Where(h => h.CountryCode == countryCode && h.Date == date)
            .ToList();

        Assert.Single(saved);
        Assert.Equal("Maundy Thursday", saved[0].LocalName);
    }

    [Fact]
    public async Task IngestHolidaysForYearsAsync_PersistsMergedtypes_ForDeduplicatedRows()
    {
        // Arrange
        var countryCode = "US";
        const int year = 2026;

        _fakeApiClient.SetupResponse(countryCode, year, new[]
        {
            new NagerDateApiResponse
            {
                date = new DateOnly(year, 01, 01),
                name = "New Year", localName = "New Year",
                types = new List<string> { "Public", "Bank" }
            },
            new NagerDateApiResponse
            {
                date = new DateOnly(year, 01, 01),
                name = "New Year", localName = "New Year",
                types = new List<string> { "public", "School" }
            }
        });

        // Act
        await _service.IngestHolidaysForYearsAsync(new[] { countryCode }, new[] { year });

        // Assert
        var holiday = await _context.Holidays
            .SingleAsync(h => h.CountryCode == countryCode && h.Date == new DateOnly(year, 01, 01));

        var types = JsonSerializer.Deserialize<List<string>>(holiday.TypesJson) ?? new List<string>();
        Assert.Equal(3, types.Count);
        Assert.Contains("Public", types, StringComparer.OrdinalIgnoreCase);
        Assert.Contains("Bank", types, StringComparer.OrdinalIgnoreCase);
        Assert.Contains("School", types, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task BackfillSliceAsync_EnforcesMaximumYear_DoesNotProcessBeyond2070()
    {
        // Arrange
        var service = new HolidayIngestionService(
            _fakeApiClient,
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

        _fakeApiClient.SetDefaultResponse(new[]
        {
            new NagerDateApiResponse { date = new DateOnly(2069, 01, 01), name = "New Year", localName = "New Year", types = new List<string> { "Public" } }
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

        _fakeApiClient.SetupException(
            "US",
            year,
            new HttpRequestException("Not found", null, HttpStatusCode.NotFound));

        _fakeApiClient.SetupResponse("GB", year, new[]
        {
            new NagerDateApiResponse
            {
                date = new DateOnly(year, 01, 01),
                name = "New Year", localName = "New Year",
                types = new List<string> { "Public" }
            }
        });

        // Act
        await _service.IngestHolidaysForYearsAsync(countryCodes, new[] { year });

        // Assert
        var usCount = GetHolidaysForYear("US", year).Count();
        var gbCount = GetHolidaysForYear("GB", year).Count();

        Assert.Equal(0, usCount);
        Assert.Equal(1, gbCount);
    }

    [Fact]
    public async Task BackfillSliceAsync_WhenDisabled_DoesNotCallApiOrWriteCheckpoints()
    {
        // Arrange
        var service = new HolidayIngestionService(
            _fakeApiClient,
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
        Assert.Empty(_fakeApiClient.Calls);
        Assert.Empty(_context.HolidayIngestionCheckpoints);
    }

    [Fact]
    public async Task IngestHolidaysForYearsAsync_SkipsRows_WhenTypesAreMissingOrEmpty()
    {
        // Arrange
        var countryCode = "US";
        const int year = 2026;

        _fakeApiClient.SetupResponse(countryCode, year, new[]
        {
            new NagerDateApiResponse
            {
                date = new DateOnly(year, 01, 01),
                name = "New Year",
                localName = "New Year",
                types = new List<string>()
            },
            new NagerDateApiResponse
            {
                date = new DateOnly(year, 07, 04),
                name = "Independence Day",
                localName = "Independence Day",
                types = null!
            }
        });

        // Act
        await _service.IngestHolidaysForYearsAsync(new[] { countryCode }, new[] { year });

        // Assert
        var savedHolidays = GetHolidaysForYear(countryCode, year).ToList();
        Assert.Empty(savedHolidays);
    }

    [Fact]
    public async Task IngestHolidaysForYearsAsync_WhenRateLimited_ThrowsAndStopsSubsequentYears()
    {
        // Arrange
        const string countryCode = "US";
        const int failedYear = 2026;
        const int nextYear = 2027;

        _fakeApiClient.SetupException(
            countryCode,
            failedYear,
            new HttpRequestException("rate limited", null, HttpStatusCode.TooManyRequests));

        _fakeApiClient.SetupResponse(countryCode, nextYear, new[]
        {
            new NagerDateApiResponse
            {
                date = new DateOnly(nextYear, 01, 01),
                name = "New Year",
                localName = "New Year",
                types = new List<string> { "Public" }
            }
        });

        // Act
        var ex = await Assert.ThrowsAsync<HttpRequestException>(() =>
            _service.IngestHolidaysForYearsAsync(new[] { countryCode }, new[] { failedYear, nextYear }));

        // Assert
        Assert.Equal(HttpStatusCode.TooManyRequests, ex.StatusCode);
        Assert.DoesNotContain(_fakeApiClient.Calls, c => c.CountryCode == countryCode && c.Year == nextYear);
        _queryServiceMock.Verify(x => x.InvalidateCache(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task BackfillSliceAsync_WhenSliceFails_DoesNotAdvanceExistingCheckpoint()
    {
        // Arrange
        var firstCountry = SupportedCountries.Codes.OrderBy(c => c).First();
        var checkpoint = new HolidayIngestionCheckpoint
        {
            CountryCode = firstCountry,
            NextYearToIngest = 1980,
            UpdatedAt = DateTime.UtcNow
        };

        await _context.HolidayIngestionCheckpoints.AddAsync(checkpoint);
        await _context.SaveChangesAsync();

        _fakeApiClient.SetupException(
            firstCountry,
            1980,
            new HttpRequestException("downstream unavailable", null, HttpStatusCode.ServiceUnavailable));

        var service = new HolidayIngestionService(
            _fakeApiClient,
            _context,
            _loggerMock.Object,
            _queryServiceMock.Object,
            Options.Create(new IngestionOptions
            {
                BackfillEnabled = true,
                MinimumYear = 1980,
                MaximumYear = 1980,
                BackfillCountriesPerRun = 1,
                BackfillYearsPerRun = 1,
                DelayBetweenCallsMs = 0
            }));

        // Act
        await Assert.ThrowsAsync<HttpRequestException>(() => service.BackfillSliceAsync());

        // Assert
        var persisted = await _context.HolidayIngestionCheckpoints
            .SingleAsync(x => x.CountryCode == firstCountry);
        Assert.Equal(1980, persisted.NextYearToIngest);
    }

    [Fact]
    public async Task BackfillSliceAsync_WhenSliceFailsWithoutCheckpoint_DoesNotCreateCheckpoint()
    {
        // Arrange
        _fakeApiClient.SetDefaultException(
            new HttpRequestException("downstream unavailable", null, HttpStatusCode.ServiceUnavailable));

        var service = new HolidayIngestionService(
            _fakeApiClient,
            _context,
            _loggerMock.Object,
            _queryServiceMock.Object,
            Options.Create(new IngestionOptions
            {
                BackfillEnabled = true,
                MinimumYear = 1980,
                MaximumYear = 1980,
                BackfillCountriesPerRun = 1,
                BackfillYearsPerRun = 1,
                DelayBetweenCallsMs = 0
            }));

        // Act
        await Assert.ThrowsAsync<HttpRequestException>(() => service.BackfillSliceAsync());

        // Assert
        Assert.Empty(_context.HolidayIngestionCheckpoints);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }

    private IQueryable<Holiday> GetHolidaysForYear(string countryCode, int year)
    {
        var startOfYear = new DateOnly(year, 1, 1);
        var startOfNextYear = startOfYear.AddYears(1);
        return _context.Holidays.Where(h => h.CountryCode == countryCode
            && h.Date >= startOfYear
            && h.Date < startOfNextYear);
    }
}







