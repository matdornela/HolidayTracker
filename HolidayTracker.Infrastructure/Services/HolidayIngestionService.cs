namespace HolidayTracker.Infrastructure.Services;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Net;
using System.Diagnostics;
using System.Text.Json;
using HolidayTracker.Core.Constants;
using HolidayTracker.Core.Extensions;
using HolidayTracker.Core.Interfaces;
using HolidayTracker.Core.Entities;
using HolidayTracker.Core.Options;
using HolidayTracker.Infrastructure.Data;

public class HolidayIngestionService : IHolidayIngestionService
{
    private readonly INagerDateApiClient _apiClient;
    private readonly HolidayTrackerDbContext _context;
    private readonly ILogger<HolidayIngestionService> _logger;
    private readonly HolidayQueryService _queryService;
    private readonly IngestionOptions _ingestionOptions;

    public HolidayIngestionService(
        INagerDateApiClient apiClient,
        HolidayTrackerDbContext context,
        ILogger<HolidayIngestionService> logger,
        HolidayQueryService queryService,
        IOptions<IngestionOptions> ingestionOptions)
    {
        _apiClient = apiClient;
        _context = context;
        _logger = logger;
        _queryService = queryService;
        _ingestionOptions = ingestionOptions.Value;
    }

    public async Task IngestHolidaysAsync(IEnumerable<string> countryCodes, CancellationToken cancellationToken = default)
    {
        var codeList = countryCodes.ToList();
        var currentYear = DateTime.UtcNow.Year;
        var startYear = currentYear - _ingestionOptions.RollingYearsPast;
        var endYear = currentYear + _ingestionOptions.RollingYearsFuture;
        var years = Enumerable.Range(startYear, endYear - startYear + 1).ToList();

        _logger.LogInformation("Starting ingestion for {CountryCount} countries across {YearCount} years",
            codeList.Count, years.Count);

        await IngestHolidaysForYearsAsync(codeList, years, cancellationToken);

        _logger.LogInformation("Ingestion completed successfully");
    }

    public async Task IngestHolidaysForYearsAsync(
        IEnumerable<string> countryCodes,
        IEnumerable<int> years,
        CancellationToken cancellationToken = default)
    {
        var codeList = countryCodes.Select(c => c.ToUpperInvariant()).Distinct().ToList();
        var yearList = years.Distinct().OrderBy(y => y).ToList();

        foreach (var countryCode in codeList)
        {
            foreach (var year in yearList)
            {
                try
                {
                    var startOfYear = new DateOnly(year, 1, 1);
                    var startOfNextYear = startOfYear.AddYears(1);

                    // Fetch from Nager.Date API
                    var holidays = await _apiClient.GetHolidaysAsync(countryCode, year, cancellationToken);

                    if (!holidays.Any())
                    {
                        _logger.LogWarning("No holidays returned from API for {CountryCode} {Year}",
                            countryCode, year);
                        continue;
                    }

                    // Transform and persist
                    var entities = holidays
                        .GroupBy(h => new
                        {
                            CountryCode = countryCode,
                            Date = h.date,
                            LocalName = h.localName.Trim()
                        })
                        .Select(group =>
                        {
                            var first = group.First();
                            var mergedHolidayTypes = group
                                .SelectMany(h => h.types ?? Enumerable.Empty<string>())
                                .Where(t => !string.IsNullOrWhiteSpace(t))
                                .Distinct(StringComparer.OrdinalIgnoreCase)
                                .ToList();

                            if (mergedHolidayTypes.Count == 0)
                            {
                                _logger.LogWarning(
                                    "Skipping holiday with no types for {CountryCode} {Year} {Date} {LocalName}",
                                    countryCode,
                                    year,
                                    first.date,
                                    first.localName);
                                return null;
                            }

                            return new Holiday
                            {
                                CountryCode = countryCode,
                                Date = first.date,
                                LocalName = first.localName.Trim(),
                                EnglishName = first.name.Trim(),
                                DayOfWeek = (int)first.date.DayOfWeek,
                                IsWeekend = first.date.DayOfWeek == DayOfWeek.Saturday || first.date.DayOfWeek == DayOfWeek.Sunday,
                                IsPublicHoliday = mergedHolidayTypes.ContainsPublicHolidayType(),
                                TypesJson = JsonSerializer.Serialize(mergedHolidayTypes),
                                CreatedAt = DateTime.UtcNow
                            };
                        })
                        .Where(h => h is not null)
                        .Select(h => h!)
                        .ToList();

                    if (!entities.Any())
                    {
                        _logger.LogWarning("No holidays with valid types returned from API for {CountryCode} {Year}",
                            countryCode, year);
                        continue;
                    }

                    // Pre-check for duplicates to avoid constraint violations
                    var existingKeys = await _context.Holidays
                        .Where(h => h.CountryCode == countryCode
                            && h.Date >= startOfYear
                            && h.Date < startOfNextYear)
                        .Select(h => new { h.CountryCode, h.Date, LocalName = h.LocalName.Trim() })
                        .ToListAsync(cancellationToken);

                    var existingKeySet = existingKeys.ToHashSet();

                    var entitiesToInsert = entities
                        .Where(e => !existingKeySet.Contains(
                            new { e.CountryCode, e.Date, e.LocalName }))
                        .ToList();

                    if (!entitiesToInsert.Any())
                    {
                        _logger.LogInformation("All holidays already exist for {CountryCode} {Year}. Skipping insert.",
                            countryCode, year);
                        continue;
                    }

                    await _context.Holidays.AddRangeAsync(entitiesToInsert, cancellationToken);
                    try
                    {
                        await _context.SaveChangesAsync(cancellationToken);
                    }
                    catch (DbUpdateException dbEx)
                    {
                        if (!IsUniqueConstraintViolation(dbEx))
                        {
                            throw;
                        }

                        _logger.LogInformation(
                            "Detected concurrent insert conflict for {CountryCode} {Year}. Skipping duplicate writes.",
                            countryCode,
                            year);
                        _context.ChangeTracker.Clear();
                        continue;
                    }

                    // Invalidate cache for this country
                    _queryService.InvalidateCache(countryCode);

                    _logger.LogInformation("Ingested {Count} holidays for {CountryCode} {Year}",
                        entitiesToInsert.Count, countryCode, year);

                    if (_ingestionOptions.DelayBetweenCallsMs > 0)
                    {
                        await Task.Delay(_ingestionOptions.DelayBetweenCallsMs, cancellationToken);
                    }
                }
                catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound || ex.StatusCode == HttpStatusCode.Gone)
                {
                    _logger.LogWarning(
                        ex,
                        "Country support drift detected: EventType=country_no_longer_supported CountryCode={CountryCode} Year={Year} StatusCode={StatusCode}",
                        countryCode,
                        year,
                        ex.StatusCode);
                    continue;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error ingesting holidays for {CountryCode} {Year}",
                        countryCode, year);
                    throw;
                }
            }
        }
    }

    public async Task BackfillSliceAsync(CancellationToken cancellationToken = default)
    {
        if (!_ingestionOptions.BackfillEnabled)
        {
            _logger.LogInformation("Backfill is disabled. Skipping run.");
            return;
        }

        var maxYear = _ingestionOptions.MaximumYear;
        var supportedCountries = SupportedCountries.Codes.OrderBy(c => c).ToList();

        var checkpoints = await _context.HolidayIngestionCheckpoints
            .AsNoTracking()
            .ToDictionaryAsync(x => x.CountryCode, x => x, cancellationToken);

        var candidates = supportedCountries
            .Select(code => new
            {
                CountryCode = code,
                NextYear = checkpoints.TryGetValue(code, out var cp)
                    ? cp.NextYearToIngest
                    : _ingestionOptions.MinimumYear
            })
            .Where(x => x.NextYear <= maxYear)
            .OrderBy(x => x.NextYear)
            .ThenBy(x => x.CountryCode)
            .Take(_ingestionOptions.BackfillCountriesPerRun)
            .ToList();

        if (!candidates.Any())
        {
            _logger.LogInformation("Backfill is complete for all supported countries up to year {TargetYear}", maxYear);
            return;
        }

        foreach (var candidate in candidates)
        {
            var sliceMaxYear = Math.Min(maxYear, candidate.NextYear + _ingestionOptions.BackfillYearsPerRun - 1);
            var yearsToIngest = Enumerable.Range(candidate.NextYear, sliceMaxYear - candidate.NextYear + 1).ToList();
            var sliceStopwatch = Stopwatch.StartNew();

            _logger.LogInformation(
                "Backfill slice started for {CountryCode}: years {SliceStartYear}-{SliceEndYear}",
                candidate.CountryCode,
                candidate.NextYear,
                sliceMaxYear);

            try
            {
                await IngestHolidaysForYearsAsync(new[] { candidate.CountryCode }, yearsToIngest, cancellationToken);

                var existing = await _context.HolidayIngestionCheckpoints
                    .SingleOrDefaultAsync(x => x.CountryCode == candidate.CountryCode, cancellationToken);

                if (existing is null)
                {
                    _context.HolidayIngestionCheckpoints.Add(new HolidayIngestionCheckpoint
                    {
                        CountryCode = candidate.CountryCode,
                        NextYearToIngest = sliceMaxYear + 1,
                        UpdatedAt = DateTime.UtcNow
                    });
                }
                else
                {
                    existing.NextYearToIngest = sliceMaxYear + 1;
                    existing.UpdatedAt = DateTime.UtcNow;
                }

                await _context.SaveChangesAsync(cancellationToken);

                sliceStopwatch.Stop();
                _logger.LogInformation(
                    "Backfill slice completed for {CountryCode}: years {SliceStartYear}-{SliceEndYear} in {SliceDurationMs}ms",
                    candidate.CountryCode,
                    candidate.NextYear,
                    sliceMaxYear,
                    sliceStopwatch.ElapsedMilliseconds);
            }
            catch (Exception ex)
            {
                sliceStopwatch.Stop();
                _logger.LogError(
                    ex,
                    "Backfill slice failed for {CountryCode}: years {SliceStartYear}-{SliceEndYear} after {SliceDurationMs}ms",
                    candidate.CountryCode,
                    candidate.NextYear,
                    sliceMaxYear,
                    sliceStopwatch.ElapsedMilliseconds);
                throw;
            }
        }
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException exception)
    {
        // Race window exists between pre-check query and SaveChanges.
        // Another process may insert a duplicate between lines 93-104 and line 117.
        // Rely solely on SQL Server error codes (2601 = unique key, 2627 = primary key).
        Exception? current = exception;
        while (current is not null)
        {
            if (current is SqlException sqlException && (sqlException.Number == 2601 || sqlException.Number == 2627))
            {
                return true;
            }

            current = current.InnerException;
        }

        return false;
    }
}
