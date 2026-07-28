namespace HolidayTracker.Web.Controllers;

using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using HolidayTracker.Core.Interfaces;
using HolidayTracker.Core.DTOs;
using HolidayTracker.Core.Constants;
using HolidayTracker.Core.Options;

/// <summary>
/// REST API endpoints for querying holiday data.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class HolidaysController : ControllerBase
{
    private readonly IHolidayQueryService _queryService;
    private readonly ILogger<HolidaysController> _logger;
    private readonly IngestionOptions _ingestionOptions;

    public HolidaysController(
        IHolidayQueryService queryService,
        ILogger<HolidaysController> logger,
        IOptions<IngestionOptions> ingestionOptions)
    {
        _queryService = queryService;
        _logger = logger;
        _ingestionOptions = ingestionOptions.Value;
    }

    /// <summary>
    /// Get the last 3 celebrated holidays for a given country.
    /// </summary>
    /// <param name="countryCode">ISO 3166-1 alpha-2 country code (e.g., 'US', 'GB')</param>
    /// <returns>List of the last 3 celebrated holidays</returns>
    [HttpGet("last-3/{countryCode}")]
    public async Task<IActionResult> GetLast3Holidays(string countryCode, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(countryCode) || countryCode.Length != 2 || !SupportedCountries.IsSupported(countryCode))
        {
            return BadRequest(new { error = "Country code must be a supported 2-letter ISO code" });
        }

        try
        {
            var holidays = await _queryService.GetLast3HolidaysAsync(countryCode.ToUpper(), cancellationToken);
            _logger.LogInformation("Retrieved last 3 holidays for country: {CountryCode}", countryCode);
            return Ok(holidays);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving last 3 holidays for country: {CountryCode}", countryCode);
            throw;
        }
    }

    /// <summary>
    /// Get the count of public weekday (non-weekend) holidays for specified countries in a given year.
    /// Results are sorted in descending order by count.
    /// </summary>
    /// <param name="year">The year to query</param>
    /// <param name="countryCodes">Comma-separated list of country codes (e.g., 'US,GB,DE')</param>
    /// <returns>List of country codes with their public weekday holiday counts, sorted descending</returns>
    [HttpGet("weekday-count/{year}")]
    public async Task<IActionResult> GetWeekdayHolidayCount(int year, [FromQuery] string countryCodes, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(countryCodes))
        {
            return BadRequest(new { error = "Country codes query parameter is required (e.g., ?countryCodes=US,GB,DE)" });
        }

        if (year < _ingestionOptions.MinimumYear || year > _ingestionOptions.MaximumYear)
        {
            return BadRequest(new { error = $"Year must be between {_ingestionOptions.MinimumYear} and {_ingestionOptions.MaximumYear}" });
        }

        try
        {
            var codes = countryCodes.Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(c => c.Trim().ToUpper())
                .Where(c => c.Length == 2 && SupportedCountries.IsSupported(c))
                .Distinct()
                .ToList();

            if (!codes.Any())
            {
                return BadRequest(new { error = "No valid supported country codes provided" });
            }

            var counts = await _queryService.GetWeekdayHolidayCountAsync(year, codes, cancellationToken);
            _logger.LogInformation("Retrieved weekday holiday counts for {Count} countries in year {Year}", codes.Count, year);
            return Ok(counts);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving weekday holiday counts for year: {Year}", year);
            throw;
        }
    }

    /// <summary>
    /// Get shared holidays between two countries for a given year.
    /// Returns deduplicated list of dates celebrated in both countries.
    /// </summary>
    /// <param name="year">The year to query</param>
    /// <param name="countryCode1">First country code</param>
    /// <param name="countryCode2">Second country code</param>
    /// <returns>List of shared holiday dates with local names from both countries</returns>
    [HttpGet("shared/{year}/{countryCode1}/{countryCode2}")]
    public async Task<IActionResult> GetSharedHolidays(int year, string countryCode1, string countryCode2, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(countryCode1) || countryCode1.Length != 2 || !SupportedCountries.IsSupported(countryCode1))
        {
            return BadRequest(new { error = "First country code must be a supported 2-letter ISO code" });
        }

        if (string.IsNullOrWhiteSpace(countryCode2) || countryCode2.Length != 2 || !SupportedCountries.IsSupported(countryCode2))
        {
            return BadRequest(new { error = "Second country code must be a supported 2-letter ISO code" });
        }

        if (year < _ingestionOptions.MinimumYear || year > _ingestionOptions.MaximumYear)
        {
            return BadRequest(new { error = $"Year must be between {_ingestionOptions.MinimumYear} and {_ingestionOptions.MaximumYear}" });
        }

        if (countryCode1.Equals(countryCode2, StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { error = "Country codes must be different" });
        }

        try
        {
            var sharedHolidays = await _queryService.GetSharedHolidaysAsync(
                year,
                countryCode1.ToUpper(),
                countryCode2.ToUpper(),
                cancellationToken);
            _logger.LogInformation("Retrieved shared holidays for {Country1} and {Country2} in year {Year}",
                countryCode1, countryCode2, year);
            return Ok(sharedHolidays);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving shared holidays for {Country1} and {Country2} in year {Year}",
                countryCode1, countryCode2, year);
            throw;
        }
    }
}
