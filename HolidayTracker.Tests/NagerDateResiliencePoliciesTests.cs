using System.Net;
using System.Net.Http.Headers;
using HolidayTracker.Infrastructure.Resilience;
using Polly;
using Polly.CircuitBreaker;
using Polly.Retry;
using Polly.Timeout;
using Xunit;

namespace HolidayTracker.Tests;

[Trait("Category", TestCategories.Unit)]
public class NagerDateResiliencePoliciesTests
{
    [Fact]
    public async Task RetryPolicy_RetriesThreeTimesBeforeSuccess()
    {
        // Arrange
        var attempts = 0;
        var policy = NagerDateResiliencePolicies.CreateRetryPolicy(
            sleepDurationProvider: _ => TimeSpan.Zero);

        // Act
        var response = await policy.ExecuteAsync(() =>
        {
            attempts++;
            if (attempts <= 3)
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        });

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(4, attempts);
    }

    [Fact]
    public async Task CircuitBreakerPolicy_OpensAfterConfiguredFailures()
    {
        // Arrange
        var policy = NagerDateResiliencePolicies.CreateCircuitBreakerPolicy(
            handledEventsAllowedBeforeBreaking: 3,
            durationOfBreak: TimeSpan.FromMinutes(1));

        // Act - first three handled failures are recorded by the breaker
        for (var i = 0; i < 3; i++)
        {
            var response = await policy.ExecuteAsync(() =>
                Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)));

            Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        }

        // Assert - subsequent call is short-circuited
        await Assert.ThrowsAnyAsync<BrokenCircuitException>(() => policy.ExecuteAsync(() =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK))));
    }

    [Fact]
    public async Task TimeoutPolicy_ThrowsTimeoutRejectedException_WhenExecutionExceedsLimit()
    {
        // Arrange
        var policy = NagerDateResiliencePolicies.CreateTimeoutPolicy(TimeSpan.FromMilliseconds(50));

        // Act + Assert
        await Assert.ThrowsAsync<TimeoutRejectedException>(() => policy.ExecuteAsync(async cancellationToken =>
        {
            await Task.Delay(TimeSpan.FromMilliseconds(250), cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        }, CancellationToken.None));
    }

    [Fact]
    public void ResolveRetryDelay_UsesRetryAfterDelta_For429Response()
    {
        var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
        response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(7));

        var outcome = new DelegateResult<HttpResponseMessage>(response);
        var delay = NagerDateResiliencePolicies.ResolveRetryDelay(1, outcome, _ => TimeSpan.FromSeconds(2));

        Assert.Equal(TimeSpan.FromSeconds(7), delay);
    }

    [Fact]
    public void ResolveRetryDelay_UsesFallback_WhenRetryAfterMissing()
    {
        var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
        var outcome = new DelegateResult<HttpResponseMessage>(response);

        var delay = NagerDateResiliencePolicies.ResolveRetryDelay(2, outcome, attempt => TimeSpan.FromSeconds(attempt));

        Assert.Equal(TimeSpan.FromSeconds(2), delay);
    }

    [Fact]
    public void TryGetRetryAfterDelay_ReadsRetryAfterDate()
    {
        var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
        response.Headers.RetryAfter = new RetryConditionHeaderValue(DateTimeOffset.UtcNow.AddSeconds(2));

        var success = NagerDateResiliencePolicies.TryGetRetryAfterDelay(response, out var delay);

        Assert.True(success);
        Assert.True(delay > TimeSpan.Zero);
    }
}