namespace HolidayTracker.Infrastructure.Services;

using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using HolidayTracker.Core.Interfaces;
using HolidayTracker.Core.DTOs;
using HolidayTracker.Infrastructure.Data;

public class HolidayQueryService : IHolidayQueryService
{
    private readonly HolidayTrackerDbContext _context;
    private readonly IMemoryCache _cache;
    private readonly ILogger<HolidayQueryService> _logger;
    private readonly ConcurrentDictionary<string, ConcurrentDictionary<string, byte>> _cacheKeysByCountry = new(StringComparer.OrdinalIgnoreCase);
    private const int CacheExpirationMinutes = 24 * 60; // 24 hours

    public HolidayQueryService(
        HolidayTrackerDbContext context,
        IMemoryCache cache,
        ILogger<HolidayQueryService> logger)
    {
        _context = context;
        _cache = cache;
        _logger = logger;
    }

    public async Task<IEnumerable<LastCelebratedHolidayDto>> GetLast3HolidaysAsync(
        string countryCode,
        CancellationToken cancellationToken = default)
    {
        var today = DateTime.UtcNow.Date;
        var cacheKey = $"last3_holidays_{countryCode}_{today:yyyyMMdd}";

        if (_cache.TryGetValue(cacheKey, out IEnumerable<LastCelebratedHolidayDto>? cached))
        {
            _logger.LogInformation("Cache hit for {CacheKey}", cacheKey);
            return cached!;
        }

        var holidays = await _context.Holidays
            .Where(h => h.CountryCode == countryCode && h.Date <= today)
            .AsNoTracking()
            // Group by date only: multiple local names on the same date still count as one celebrated holiday.
            .GroupBy(h => h.Date)
            .Select(g => new LastCelebratedHolidayDto
            {
                Date = g.Key,
                Name = g.Min(x => x.LocalName) ?? string.Empty
            })
            .OrderByDescending(h => h.Date)
            .Take(3)
            .ToListAsync(cancellationToken);

        _cache.Set(cacheKey, holidays, TimeSpan.FromMinutes(CacheExpirationMinutes));
        RegisterCacheKey(cacheKey, new[] { countryCode });
        _logger.LogInformation("Retrieved {Count} last holidays for {CountryCode}", holidays.Count, countryCode);

        return holidays;
    }

    public async Task<IEnumerable<WeekdayHolidayCountDto>> GetWeekdayHolidayCountAsync(
        int year,
        IEnumerable<string> countryCodes,
        CancellationToken cancellationToken = default)
    {
        var codeList = countryCodes.ToList();
        var cacheKey = $"weekday_holidays_{year}_{string.Join("_", codeList.OrderBy(c => c))}";

        if (_cache.TryGetValue(cacheKey, out IEnumerable<WeekdayHolidayCountDto>? cached))
        {
            _logger.LogInformation("Cache hit for {CacheKey}", cacheKey);
            return cached!;
        }

        var counts = await _context.Holidays
            .Where(h => h.Year == year && codeList.Contains(h.CountryCode) && !h.IsWeekend)
            .AsNoTracking()
            // Distinct by (country, date): a date with multiple local names counts as one holiday, not several.
            .Select(h => new { h.CountryCode, h.Date })
            .Distinct()
            .GroupBy(h => h.CountryCode)
            .Select(g => new WeekdayHolidayCountDto
            {
                CountryCode = g.Key,
                Count = g.Count()
            })
            .OrderByDescending(x => x.Count)
            .ToListAsync(cancellationToken);

        _cache.Set(cacheKey, counts, TimeSpan.FromMinutes(CacheExpirationMinutes));
        RegisterCacheKey(cacheKey, codeList);
        _logger.LogInformation("Retrieved weekday holiday counts for {Count} countries in year {Year}", 
            counts.Count, year);

        return counts;
    }

    public async Task<IEnumerable<SharedHolidayDto>> GetSharedHolidaysAsync(
        int year,
        string countryCode1,
        string countryCode2,
        CancellationToken cancellationToken = default)
    {
        var cacheKey = $"shared_holidays_{year}_{countryCode1}_{countryCode2}";

        if (_cache.TryGetValue(cacheKey, out IEnumerable<SharedHolidayDto>? cached))
        {
            _logger.LogInformation("Cache hit for {CacheKey}", cacheKey);
            return cached!;
        }


        var perDatePerCountry = await _context.Holidays
            .Where(h => h.Year == year && (h.CountryCode == countryCode1 || h.CountryCode == countryCode2))
            .AsNoTracking()
            .GroupBy(h => new { h.Date, h.CountryCode })
            .Select(g => new
            {
                g.Key.Date,
                g.Key.CountryCode,
                LocalName = g.Min(x => x.LocalName)
            })
            .ToListAsync(cancellationToken);

        var sharedHolidays = perDatePerCountry
            .GroupBy(x => x.Date)
            .Select(g => new
            {
                Date = g.Key,
                First  = g.Where(x => x.CountryCode == countryCode1).Select(x => x.LocalName).SingleOrDefault(),
                Second = g.Where(x => x.CountryCode == countryCode2).Select(x => x.LocalName).SingleOrDefault()
            })
            .Where(x => x.First is not null && x.Second is not null)
            .Select(x => new SharedHolidayDto
            {
                Date = x.Date,
                FirstLocalNameCountry  = x.First!,
                SecondLocalNameCountry = x.Second!
            })
            .OrderBy(h => h.Date)
            .ToList();

        _cache.Set(cacheKey, sharedHolidays, TimeSpan.FromMinutes(CacheExpirationMinutes));
        RegisterCacheKey(cacheKey, new[] { countryCode1, countryCode2 });
        _logger.LogInformation("Retrieved {Count} shared holidays between {Country1} and {Country2} for year {Year}",
            sharedHolidays.Count, countryCode1, countryCode2, year);

        return sharedHolidays;
    }

    public virtual void InvalidateCache(string countryCode)
    {
        var today = DateTime.UtcNow.Date;
        _cache.Remove($"last3_holidays_{countryCode}_{today:yyyyMMdd}");

        var normalizedCountryCode = countryCode.ToUpperInvariant();
        if (_cacheKeysByCountry.TryGetValue(normalizedCountryCode, out var countryCacheKeys))
        {
            foreach (var cacheKey in countryCacheKeys.Keys)
            {
                _cache.Remove(cacheKey);
            }

            _cacheKeysByCountry.TryRemove(normalizedCountryCode, out _);

            foreach (var (_, keys) in _cacheKeysByCountry)
            {
                foreach (var cacheKey in countryCacheKeys.Keys)
                {
                    keys.TryRemove(cacheKey, out _);
                }
            }
        }

        _logger.LogInformation("Invalidated cache for country {CountryCode}", countryCode);
    }

    private void RegisterCacheKey(string cacheKey, IEnumerable<string> countryCodes)
    {
        foreach (var countryCode in countryCodes)
        {
            var normalizedCountryCode = countryCode.ToUpperInvariant();
            var keys = _cacheKeysByCountry.GetOrAdd(normalizedCountryCode,
                _ => new ConcurrentDictionary<string, byte>(StringComparer.Ordinal));
            keys.TryAdd(cacheKey, 0);
        }
    }
}
