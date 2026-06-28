namespace HolidayTracker.Infrastructure.Jobs;

using Hangfire;
using HolidayTracker.Core.Interfaces;
using Microsoft.Extensions.Logging;

public class HolidayBackfillJob
{
    private const string JobName = "HolidayBackfillJob";
    private readonly IHolidayIngestionService _ingestionService;
    private readonly ILogger<HolidayBackfillJob> _logger;

    public HolidayBackfillJob(
        IHolidayIngestionService ingestionService,
        ILogger<HolidayBackfillJob> logger)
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

        _logger.LogInformation("Starting Hangfire holiday backfill job");

        try
        {
            await _ingestionService.BackfillSliceAsync();
            _logger.LogInformation("Holiday backfill job completed successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Holiday backfill job failed");
            throw;
        }
    }
}
