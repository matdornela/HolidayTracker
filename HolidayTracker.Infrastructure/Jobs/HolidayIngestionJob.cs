namespace HolidayTracker.Infrastructure.Jobs;

using Hangfire;
using Microsoft.Extensions.Logging;
using HolidayTracker.Core.Interfaces;
using HolidayTracker.Core.Constants;

public class HolidayIngestionJob
{
    private const string JobName = "HolidayIngestionJob";
    private readonly IHolidayIngestionService _ingestionService;
    private readonly ILogger<HolidayIngestionJob> _logger;
    private static readonly string[] DefaultCountries = SupportedCountries.Codes.ToArray();

    public HolidayIngestionJob(
        IHolidayIngestionService ingestionService,
        ILogger<HolidayIngestionJob> logger)
    {
        _ingestionService = ingestionService;
        _logger = logger;
    }

    [DisableConcurrentExecution(60 * 60)]
    public async Task ExecuteAsync()
    {
        using var scope = _logger.BeginScope(new Dictionary<string, object>
        {
            ["JobName"] = JobName
        });

        _logger.LogInformation("Starting Hangfire holiday ingestion job");

        try
        {
            await _ingestionService.IngestHolidaysAsync(DefaultCountries);
            _logger.LogInformation("Holiday ingestion job completed successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Holiday ingestion job failed");
            throw;
        }
    }
}
