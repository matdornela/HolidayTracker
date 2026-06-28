namespace HolidayTracker.Core.Interfaces;

public interface INagerDateApiClient
{
    /// <summary>
    /// Fetches holidays for a specific country and year from the Nager.Date API.
    /// </summary>
    Task<IEnumerable<DTOs.NagerDateApiResponse>> GetHolidaysAsync(string countryCode, int year, CancellationToken cancellationToken = default);
}
