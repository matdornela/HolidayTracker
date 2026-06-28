using System.Net;
using System.Net.Http.Json;
using HolidayTracker.Core.DTOs;
using Xunit;

namespace HolidayTracker.Tests;

public class HolidaysApiTests : IClassFixture<HolidaysApiWebApplicationFactory>
{
    private readonly HttpClient _client;

    public HolidaysApiTests(HolidaysApiWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetLast3_WithValidCountryCode_ReturnsOrderedDistinctDates()
    {
        var response = await _client.GetAsync("/api/holidays/last-3/US");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<List<LastCelebratedHolidayDto>>();
        Assert.NotNull(payload);
        Assert.Equal(3, payload.Count);
        Assert.Equal(new DateTime(2026, 06, 19), payload[0].Date);
        Assert.Equal("Juneteenth", payload[0].Name);
        Assert.Equal(new DateTime(2026, 05, 25), payload[1].Date);
        Assert.Equal(new DateTime(2026, 01, 01), payload[2].Date);
        Assert.Equal("Alpha New Year", payload[2].Name);
    }

    [Fact]
    public async Task GetLast3_WithInvalidCountryCode_Returns400()
    {
        var response = await _client.GetAsync("/api/holidays/last-3/INVALID");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetWeekdayCount_WithValidYearAndCountryCodes_ReturnsSortedCounts()
    {
        var response = await _client.GetAsync("/api/holidays/weekday-count/2026?countryCodes=US,GB,DE");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<List<WeekdayHolidayCountDto>>();
        Assert.NotNull(payload);
        Assert.Equal(3, payload.Count);
        Assert.Equal("US", payload[0].CountryCode);
        Assert.Equal(3, payload[0].Count);
        Assert.Equal("GB", payload[1].CountryCode);
        Assert.Equal(2, payload[1].Count);
        Assert.Equal("DE", payload[2].CountryCode);
        Assert.Equal(1, payload[2].Count);
    }

    [Fact]
    public async Task GetWeekdayCount_WithoutCountryCodes_Returns400()
    {
        var response = await _client.GetAsync("/api/holidays/weekday-count/2026");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetShared_WithValidParameters_ReturnsOneRowPerSharedDate()
    {
        var response = await _client.GetAsync("/api/holidays/shared/2026/US/GB");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<List<SharedHolidayDto>>();
        Assert.NotNull(payload);
        Assert.Single(payload);
        Assert.Equal(new DateTime(2026, 01, 01), payload[0].Date);
        Assert.Equal("Alpha New Year", payload[0].FirstLocalNameCountry);
        Assert.Equal("Beta Day", payload[0].SecondLocalNameCountry);
    }

    [Fact]
    public async Task GetShared_WithSameCountryCode_Returns400()
    {
        var response = await _client.GetAsync("/api/holidays/shared/2026/US/US");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
