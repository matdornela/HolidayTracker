using System.Net;
using System.Text.Json;
using HolidayTracker.Core.DTOs;
using HolidayTracker.Core.Interfaces;
using HolidayTracker.Infrastructure.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace HolidayTracker.Tests;

[Trait("Category", TestCategories.Integration)]
public class ApiGracefulDegradationTests
{
    [Fact]
    public async Task Last3_WhenDownstreamReturns503_ReturnsServiceUnavailableMessage()
    {
        await using var factory = new ThrowingQueryWebApplicationFactory(
            new HttpRequestException("Service unavailable", null, HttpStatusCode.ServiceUnavailable));
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/holidays/last-3/US");
        var payload = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        AssertErrorResponse(payload, 503, "Service temporarily unavailable. Please try again later.");
    }

    [Fact]
    public async Task Last3_WhenDownstreamTimesOut_ReturnsServiceUnavailableMessage()
    {
        await using var factory = new ThrowingQueryWebApplicationFactory(
            new HttpRequestException("timeout", new TimeoutException("timed out")));
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/holidays/last-3/US");
        var payload = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        AssertErrorResponse(payload, 503, "Service temporarily unavailable. Please try again later.");
    }

    [Fact]
    public async Task Last3_WhenUnexpectedFailureOccurs_Returns500Message()
    {
        await using var factory = new ThrowingQueryWebApplicationFactory(new InvalidOperationException("boom"));
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/holidays/last-3/US");
        var payload = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        AssertErrorResponse(payload, 500, "An unexpected error occurred");
    }

    [Fact]
    public async Task Last3_WhenDownstreamReturns429_ReturnsServiceUnavailableMessage()
    {
        await using var factory = new ThrowingQueryWebApplicationFactory(
            new HttpRequestException("rate limited", null, HttpStatusCode.TooManyRequests));
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/holidays/last-3/US");
        var payload = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        AssertErrorResponse(payload, 503, "Service temporarily unavailable. Please try again later.");
    }

    [Fact]
    public async Task WeekdayCount_WhenDownstreamReturns503_ReturnsServiceUnavailableMessage()
    {
        await using var factory = new ThrowingQueryWebApplicationFactory(
            new HttpRequestException("Service unavailable", null, HttpStatusCode.ServiceUnavailable));
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/holidays/weekday-count/2026?countryCodes=US,GB");
        var payload = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        AssertErrorResponse(payload, 503, "Service temporarily unavailable. Please try again later.");
    }

    [Fact]
    public async Task WeekdayCount_WhenDownstreamReturns429_ReturnsServiceUnavailableMessage()
    {
        await using var factory = new ThrowingQueryWebApplicationFactory(
            new HttpRequestException("rate limited", null, HttpStatusCode.TooManyRequests));
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/holidays/weekday-count/2026?countryCodes=US,GB");
        var payload = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        AssertErrorResponse(payload, 503, "Service temporarily unavailable. Please try again later.");
    }

    [Fact]
    public async Task WeekdayCount_WhenDownstreamTimesOut_ReturnsServiceUnavailableMessage()
    {
        await using var factory = new ThrowingQueryWebApplicationFactory(
            new HttpRequestException("timeout", new TimeoutException("timed out")));
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/holidays/weekday-count/2026?countryCodes=US,GB");
        var payload = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        AssertErrorResponse(payload, 503, "Service temporarily unavailable. Please try again later.");
    }

    [Fact]
    public async Task WeekdayCount_WhenUnexpectedFailureOccurs_Returns500Message()
    {
        await using var factory = new ThrowingQueryWebApplicationFactory(new InvalidOperationException("boom"));
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/holidays/weekday-count/2026?countryCodes=US,GB");
        var payload = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        AssertErrorResponse(payload, 500, "An unexpected error occurred");
    }

    [Fact]
    public async Task Shared_WhenDownstreamReturns503_ReturnsServiceUnavailableMessage()
    {
        await using var factory = new ThrowingQueryWebApplicationFactory(
            new HttpRequestException("Service unavailable", null, HttpStatusCode.ServiceUnavailable));
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/holidays/shared/2026/US/GB");
        var payload = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        AssertErrorResponse(payload, 503, "Service temporarily unavailable. Please try again later.");
    }

    [Fact]
    public async Task Shared_WhenDownstreamReturns429_ReturnsServiceUnavailableMessage()
    {
        await using var factory = new ThrowingQueryWebApplicationFactory(
            new HttpRequestException("rate limited", null, HttpStatusCode.TooManyRequests));
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/holidays/shared/2026/US/GB");
        var payload = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        AssertErrorResponse(payload, 503, "Service temporarily unavailable. Please try again later.");
    }

    [Fact]
    public async Task Shared_WhenDownstreamTimesOut_ReturnsServiceUnavailableMessage()
    {
        await using var factory = new ThrowingQueryWebApplicationFactory(
            new HttpRequestException("timeout", new TimeoutException("timed out")));
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/holidays/shared/2026/US/GB");
        var payload = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        AssertErrorResponse(payload, 503, "Service temporarily unavailable. Please try again later.");
    }

    [Fact]
    public async Task Shared_WhenUnexpectedFailureOccurs_Returns500Message()
    {
        await using var factory = new ThrowingQueryWebApplicationFactory(new InvalidOperationException("boom"));
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/holidays/shared/2026/US/GB");
        var payload = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        AssertErrorResponse(payload, 500, "An unexpected error occurred");
    }

    private static void AssertErrorResponse(string payload, int expectedStatusCode, string expectedMessage)
    {
        using var doc = JsonDocument.Parse(payload);
        var root = doc.RootElement;

        Assert.True(root.TryGetProperty("statusCode", out var statusCode));
        Assert.Equal(expectedStatusCode, statusCode.GetInt32());
        Assert.True(root.TryGetProperty("message", out var message));
        Assert.Equal(expectedMessage, message.GetString());
        Assert.True(root.TryGetProperty("timestamp", out _));
    }

    private sealed class ThrowingQueryWebApplicationFactory : WebApplicationFactory<Program>
    {
        private readonly Exception _exceptionToThrow;

        public ThrowingQueryWebApplicationFactory(Exception exceptionToThrow)
        {
            _exceptionToThrow = exceptionToThrow;
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IHolidayQueryService>();
                services.RemoveAll<HolidayQueryService>();
                services.AddSingleton<IHolidayQueryService>(new ThrowingHolidayQueryService(_exceptionToThrow));
            });
        }
    }

    private sealed class ThrowingHolidayQueryService : IHolidayQueryService
    {
        private readonly Exception _exceptionToThrow;

        public ThrowingHolidayQueryService(Exception exceptionToThrow)
        {
            _exceptionToThrow = exceptionToThrow;
        }

        public Task<IEnumerable<LastCelebratedHolidayDto>> GetLast3HolidaysAsync(string countryCode, CancellationToken cancellationToken = default)
        {
            return Task.FromException<IEnumerable<LastCelebratedHolidayDto>>(_exceptionToThrow);
        }

        public Task<IEnumerable<WeekdayHolidayCountDto>> GetWeekdayHolidayCountAsync(int year, IEnumerable<string> countryCodes, CancellationToken cancellationToken = default)
        {
            return Task.FromException<IEnumerable<WeekdayHolidayCountDto>>(_exceptionToThrow);
        }

        public Task<IEnumerable<SharedHolidayDto>> GetSharedHolidaysAsync(int year, string countryCode1, string countryCode2, CancellationToken cancellationToken = default)
        {
            return Task.FromException<IEnumerable<SharedHolidayDto>>(_exceptionToThrow);
        }
    }
}
