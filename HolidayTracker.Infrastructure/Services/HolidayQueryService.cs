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
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _cacheLocks = new(StringComparer.Ordinal);
    private readonly Func<HolidayTrackerDbContext, string, DateOnly, IAsyncEnumerable<LastCelebratedHolidayDto>> _last3CompiledQuery;
    private readonly Func<HolidayTrackerDbContext, string, string, DateOnly, DateOnly, IAsyncEnumerable<SharedHolidayDto>> _sharedCompiledQuery;
    private const int CacheExpirationMinutes = 24 * 60; // 24 hours

    public HolidayQueryService(
        HolidayTrackerDbContext context,
        IMemoryCache cache,
        ILogger<HolidayQueryService> logger)
    {
        _context = context;
        _cache = cache;
        _logger = logger;
        _last3CompiledQuery = EF.CompileAsyncQuery((HolidayTrackerDbContext dbContext, string countryCode, DateOnly today) =>
            dbContext.Holidays
                .Where(h => h.CountryCode == countryCode && h.Date <= today)
                .AsNoTracking()
                .GroupBy(h => h.Date)
                .Select(g => new LastCelebratedHolidayDto
                {
                    Date = g.Key,
                    Name = g.Min(x => x.LocalName) ?? string.Empty
                })
                .OrderByDescending(h => h.Date)
                .Take(3));

        _sharedCompiledQuery = EF.CompileAsyncQuery((HolidayTrackerDbContext dbContext, string countryCode1, string countryCode2, DateOnly startOfYear, DateOnly startOfNextYear) =>
            from first in dbContext.Holidays.AsNoTracking()
            where first.CountryCode == countryCode1
                && first.Date >= startOfYear
                && first.Date < startOfNextYear
            join second in dbContext.Holidays.AsNoTracking() on first.Date equals second.Date
            where second.CountryCode == countryCode2
                && second.Date >= startOfYear
                && second.Date < startOfNextYear
            group new { first, second } by first.Date
            into g
            orderby g.Key
            select new SharedHolidayDto
            {
                Date = g.Key,
                FirstLocalNameCountry = g.Min(x => x.first.LocalName) ?? string.Empty,
                SecondLocalNameCountry = g.Min(x => x.second.LocalName) ?? string.Empty
            });
    }

    public async Task<IEnumerable<LastCelebratedHolidayDto>> GetLast3HolidaysAsync(
        string countryCode,
        CancellationToken cancellationToken = default)
    {
        // TODO: Allow number of holidays to be configurable in the future. For now, this endpoint always returns the last 3.
        var normalizedCountryCode = NormalizeCountryCode(countryCode);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var cacheKey = $"last3_holidays_{normalizedCountryCode}_{today:yyyyMMdd}";

        return await GetOrCreateCacheValueAsync(
            cacheKey,
            new[] { normalizedCountryCode },
            async () => await ToListAsync(
                _last3CompiledQuery(_context, normalizedCountryCode, today),
                cancellationToken),
            cancellationToken);
    }

    public async Task<IEnumerable<WeekdayHolidayCountDto>> GetWeekdayHolidayCountAsync(
        int year,
        IEnumerable<string> countryCodes,
        CancellationToken cancellationToken = default)
    {
        var codeList = NormalizeCountryCodes(countryCodes);
        var startOfYear = new DateOnly(year, 1, 1);
        var startOfNextYear = startOfYear.AddYears(1);
        var cacheKey = $"weekday_holidays_{year}_{string.Join("_", codeList)}";

        return await GetOrCreateCacheValueAsync(
            cacheKey,
            codeList,
            async () => await _context.Holidays
                .Where(h => h.Date >= startOfYear
                    && h.Date < startOfNextYear
                    && codeList.Contains(h.CountryCode)
                    && h.IsPublicHoliday
                    && !h.IsWeekend)
                .AsNoTracking()
                .Select(h => new { h.CountryCode, h.Date })
                .Distinct()
                .GroupBy(h => h.CountryCode)
                .Select(g => new WeekdayHolidayCountDto
                {
                    CountryCode = g.Key,
                    Count = g.Count()
                })
                .OrderByDescending(x => x.Count)
                .ThenBy(x => x.CountryCode)
                .ToListAsync(cancellationToken),
            cancellationToken);
    }

    public async Task<IEnumerable<SharedHolidayDto>> GetSharedHolidaysAsync(
        int year,
        string countryCode1,
        string countryCode2,
        CancellationToken cancellationToken = default)
    {
        var normalizedCountryCode1 = NormalizeCountryCode(countryCode1);
        var normalizedCountryCode2 = NormalizeCountryCode(countryCode2);
        var startOfYear = new DateOnly(year, 1, 1);
        var startOfNextYear = startOfYear.AddYears(1);
        var cacheKey = $"shared_holidays_{year}_{normalizedCountryCode1}_{normalizedCountryCode2}";

        return await GetOrCreateCacheValueAsync(
            cacheKey,
            new[] { normalizedCountryCode1, normalizedCountryCode2 },
            async () => await ToListAsync(
                _sharedCompiledQuery(_context, normalizedCountryCode1, normalizedCountryCode2, startOfYear, startOfNextYear),
                cancellationToken),
            cancellationToken);
    }

    public virtual void InvalidateCache(string countryCode)
    {
        var normalizedCountryCode = NormalizeCountryCode(countryCode);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        _cache.Remove($"last3_holidays_{normalizedCountryCode}_{today:yyyyMMdd}");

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

    private async Task<T> GetOrCreateCacheValueAsync<T>(
        string cacheKey,
        IEnumerable<string> countryCodes,
        Func<Task<T>> factory,
        CancellationToken cancellationToken)
    {
        if (_cache.TryGetValue(cacheKey, out T? cached))
        {
            _logger.LogInformation("Cache hit for {CacheKey}", cacheKey);
            return cached!;
        }

        var cacheLock = _cacheLocks.GetOrAdd(cacheKey, _ => new SemaphoreSlim(1, 1));
        await cacheLock.WaitAsync(cancellationToken);
        try
        {
            if (_cache.TryGetValue(cacheKey, out cached))
            {
                _logger.LogInformation("Cache hit for {CacheKey}", cacheKey);
                return cached!;
            }

            var created = await factory();
            _cache.Set(cacheKey, created, TimeSpan.FromMinutes(CacheExpirationMinutes));
            RegisterCacheKey(cacheKey, countryCodes);
            return created;
        }
        finally
        {
            cacheLock.Release();
        }
    }

    private void RegisterCacheKey(string cacheKey, IEnumerable<string> countryCodes)
    {
        foreach (var countryCode in countryCodes)
        {
            var normalizedCountryCode = NormalizeCountryCode(countryCode);
            var keys = _cacheKeysByCountry.GetOrAdd(normalizedCountryCode,
                _ => new ConcurrentDictionary<string, byte>(StringComparer.Ordinal));
            keys.TryAdd(cacheKey, 0);
        }
    }

    private static string NormalizeCountryCode(string countryCode)
    {
        return countryCode.Trim().ToUpperInvariant();
    }

    private static IReadOnlyList<string> NormalizeCountryCodes(IEnumerable<string> countryCodes)
    {
        return countryCodes
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(NormalizeCountryCode)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(c => c, StringComparer.Ordinal)
            .ToList();
    }

    private static async Task<List<T>> ToListAsync<T>(IAsyncEnumerable<T> source, CancellationToken cancellationToken)
    {
        var results = new List<T>();
        await foreach (var item in source.WithCancellation(cancellationToken))
        {
            results.Add(item);
        }

        return results;
    }
}
