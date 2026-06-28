namespace HolidayTracker.Core.Interfaces;

/// <summary>
/// Interface for data ingestion and persistence operations (write-side).
/// </summary>
public interface IHolidayIngestionService
{
    /// <summary>
    /// Ingest holidays for the specified country codes across the rolling window.
    /// </summary>
    Task IngestHolidaysAsync(IEnumerable<string> countryCodes, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ingest holidays for the specified country codes and explicit year range.
    /// </summary>
    Task IngestHolidaysForYearsAsync(
        IEnumerable<string> countryCodes,
        IEnumerable<int> years,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Execute a bounded historical backfill slice based on configured settings.
    /// </summary>
    Task BackfillSliceAsync(CancellationToken cancellationToken = default);
}
