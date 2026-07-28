namespace HolidayTracker.Infrastructure.Clients;

using HolidayTracker.Core.Interfaces;
using HolidayTracker.Core.DTOs;
using System.Text.Json;
using System.Net;
using Microsoft.Extensions.Logging;
using Polly.CircuitBreaker;
using Polly.Timeout;

public class NagerDateApiClient : INagerDateApiClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<NagerDateApiClient> _logger;
    private const string BaseUrl = "https://date.nager.at";

    public NagerDateApiClient(HttpClient httpClient, ILogger<NagerDateApiClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<IEnumerable<NagerDateApiResponse>> GetHolidaysAsync(
        string countryCode, 
        int year, 
        CancellationToken cancellationToken = default)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            var url = $"{BaseUrl}/api/v3/PublicHolidays/{year}/{countryCode}";

            var response = await _httpClient.GetAsync(url, cancellationToken);

            if (response.StatusCode == HttpStatusCode.NoContent)
            {
                stopwatch.Stop();
                _logger.LogInformation(
                    "NagerApi no content for {CountryCode} {Year}: DurationMs={DurationMs} EventType=polly_no_content",
                    countryCode, year, stopwatch.ElapsedMilliseconds);
                return Array.Empty<NagerDateApiResponse>();
            }

            response.EnsureSuccessStatusCode();

            var jsonContent = await response.Content.ReadAsStringAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(jsonContent))
            {
                stopwatch.Stop();
                _logger.LogWarning(
                    "NagerApi empty response for {CountryCode} {Year}: DurationMs={DurationMs} EventType=polly_empty_response",
                    countryCode, year, stopwatch.ElapsedMilliseconds);
                return Array.Empty<NagerDateApiResponse>();
            }

            var holidays = JsonSerializer.Deserialize<List<NagerDateApiResponse>>(jsonContent) ?? new List<NagerDateApiResponse>();
            stopwatch.Stop();
            
            _logger.LogInformation(
                "NagerApi success for {CountryCode} {Year}: HolidayCount={HolidayCount} DurationMs={DurationMs} EventType=polly_api_success",
                countryCode, year, holidays.Count, stopwatch.ElapsedMilliseconds);

            return holidays;
        }
        catch (HttpRequestException ex) when (ex.InnerException is TimeoutException)
        {
            stopwatch.Stop();
            _logger.LogWarning(
                ex,
                "NagerApi timeout for {CountryCode} {Year}: DurationMs={DurationMs} EventType=polly_timeout",
                countryCode, year, stopwatch.ElapsedMilliseconds);
            throw;
        }
        catch (TimeoutRejectedException ex)
        {
            stopwatch.Stop();
            _logger.LogWarning(
                ex,
                "NagerApi policy timeout for {CountryCode} {Year}: DurationMs={DurationMs} EventType=polly_timeout",
                countryCode,
                year,
                stopwatch.ElapsedMilliseconds);

            throw new HttpRequestException(
                "Request timed out while calling Nager.Date API.",
                ex,
                HttpStatusCode.ServiceUnavailable);
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.ServiceUnavailable)
        {
            stopwatch.Stop();
            _logger.LogError(
                ex,
                "NagerApi circuit breaker (503) for {CountryCode} {Year}: DurationMs={DurationMs} EventType=polly_circuit_breaker",
                countryCode, year, stopwatch.ElapsedMilliseconds);
            throw;
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.TooManyRequests)
        {
            stopwatch.Stop();
            _logger.LogWarning(
                ex,
                "NagerApi rate limited (429) for {CountryCode} {Year}: DurationMs={DurationMs} EventType=polly_rate_limited",
                countryCode,
                year,
                stopwatch.ElapsedMilliseconds);
            throw;
        }
        catch (BrokenCircuitException ex)
        {
            stopwatch.Stop();
            _logger.LogError(
                ex,
                "NagerApi circuit open for {CountryCode} {Year}: DurationMs={DurationMs} EventType=polly_circuit_open",
                countryCode,
                year,
                stopwatch.ElapsedMilliseconds);

            throw new HttpRequestException(
                "Nager.Date circuit is open.",
                ex,
                HttpStatusCode.ServiceUnavailable);
        }
        catch (HttpRequestException ex)
        {
            stopwatch.Stop();
            _logger.LogError(
                ex,
                "NagerApi request failed for {CountryCode} {Year}: StatusCode={StatusCode} DurationMs={DurationMs} EventType=polly_api_error",
                countryCode, year, ex.StatusCode, stopwatch.ElapsedMilliseconds);
            throw;
        }
    }
}
