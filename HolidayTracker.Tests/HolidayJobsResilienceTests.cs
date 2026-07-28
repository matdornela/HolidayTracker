using System.Net;
using HolidayTracker.Core.Interfaces;
using HolidayTracker.Infrastructure.Jobs;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace HolidayTracker.Tests;

[Trait("Category", TestCategories.Unit)]
public class HolidayJobsResilienceTests
{
    [Fact]
    public async Task HolidayIngestionJob_ExecuteAsync_CallsIngestionService()
    {
        var ingestionService = new Mock<IHolidayIngestionService>();
        var logger = new Mock<ILogger<HolidayIngestionJob>>();
        var job = new HolidayIngestionJob(ingestionService.Object, logger.Object);

        await job.ExecuteAsync();

        ingestionService.Verify(
            s => s.IngestHolidaysAsync(
                It.Is<IEnumerable<string>>(codes => codes.Contains("US")),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task HolidayIngestionJob_ExecuteAsync_RethrowsFailure_ForHangfireRetry()
    {
        var expected = new HttpRequestException("rate limited", null, HttpStatusCode.TooManyRequests);
        var ingestionService = new Mock<IHolidayIngestionService>();
        ingestionService
            .Setup(s => s.IngestHolidaysAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(expected);

        var logger = new Mock<ILogger<HolidayIngestionJob>>();
        var job = new HolidayIngestionJob(ingestionService.Object, logger.Object);

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => job.ExecuteAsync());

        Assert.Equal(HttpStatusCode.TooManyRequests, ex.StatusCode);
    }

    [Fact]
    public async Task HolidayBackfillJob_ExecuteAsync_CallsBackfillSlice()
    {
        var ingestionService = new Mock<IHolidayIngestionService>();
        var logger = new Mock<ILogger<HolidayBackfillJob>>();
        var job = new HolidayBackfillJob(ingestionService.Object, logger.Object);

        await job.ExecuteAsync();

        ingestionService.Verify(
            s => s.BackfillSliceAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task HolidayBackfillJob_ExecuteAsync_RethrowsFailure_ForHangfireRetry()
    {
        var expected = new HttpRequestException("downstream unavailable", null, HttpStatusCode.ServiceUnavailable);
        var ingestionService = new Mock<IHolidayIngestionService>();
        ingestionService
            .Setup(s => s.BackfillSliceAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(expected);

        var logger = new Mock<ILogger<HolidayBackfillJob>>();
        var job = new HolidayBackfillJob(ingestionService.Object, logger.Object);

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => job.ExecuteAsync());

        Assert.Equal(HttpStatusCode.ServiceUnavailable, ex.StatusCode);
    }
}