namespace HolidayTracker.Core.Interfaces;

using Entities;

/// <summary>
/// Interface for holiday queries and read operations (read-side).
/// </summary>
public interface IHolidayQueryService
{
    /// <summary>
    /// Get the last 3 celebrated holidays for a given country code.
    /// </summary>
    Task<IEnumerable<DTOs.LastCelebratedHolidayDto>> GetLast3HolidaysAsync(string countryCode, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get the count of weekday holidays (non-weekend) for specified country codes in a given year.
    /// Results sorted descending by count.
    /// </summary>
    Task<IEnumerable<DTOs.WeekdayHolidayCountDto>> GetWeekdayHolidayCountAsync(int year, IEnumerable<string> countryCodes, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get deduplicated list of shared holidays between two countries in a given year.
    /// </summary>
    Task<IEnumerable<DTOs.SharedHolidayDto>> GetSharedHolidaysAsync(int year, string countryCode1, string countryCode2, CancellationToken cancellationToken = default);
}
