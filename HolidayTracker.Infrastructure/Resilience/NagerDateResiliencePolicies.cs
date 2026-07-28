namespace HolidayTracker.Infrastructure.Resilience;

using Polly;
using Polly.CircuitBreaker;
using Polly.Retry;
using Polly.Timeout;

public static class NagerDateResiliencePolicies
{
    public const int RetryCount = 3;
    public const int CircuitBreakerFailuresBeforeBreak = 3;
    public static readonly TimeSpan CircuitBreakerBreakDuration = TimeSpan.FromSeconds(30);
    public static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(10);

    public static AsyncRetryPolicy<HttpResponseMessage> CreateRetryPolicy(
        int retryCount = RetryCount,
        Func<int, TimeSpan>? sleepDurationProvider = null,
        Action<DelegateResult<HttpResponseMessage>, TimeSpan, int>? onRetry = null)
    {
        var provider = sleepDurationProvider ?? (attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt)));

        return Policy
            .Handle<HttpRequestException>()
            .Or<TimeoutRejectedException>()
            .OrResult<HttpResponseMessage>(r => !r.IsSuccessStatusCode)
            .WaitAndRetryAsync<HttpResponseMessage>(
                retryCount: retryCount,
                sleepDurationProvider: (attempt, outcome, _) => ResolveRetryDelay(attempt, outcome, provider),
                onRetryAsync: (outcome, timeSpan, attempt, _) =>
                {
                    onRetry?.Invoke(outcome, timeSpan, attempt);
                    return Task.CompletedTask;
                });
    }

    public static TimeSpan ResolveRetryDelay(
        int attempt,
        DelegateResult<HttpResponseMessage> outcome,
        Func<int, TimeSpan>? fallbackProvider = null)
    {
        var provider = fallbackProvider ?? (retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)));
        if (outcome.Result?.StatusCode == System.Net.HttpStatusCode.TooManyRequests
            && TryGetRetryAfterDelay(outcome.Result, out var retryAfterDelay))
        {
            return retryAfterDelay;
        }

        return provider(attempt);
    }

    public static bool TryGetRetryAfterDelay(HttpResponseMessage response, out TimeSpan delay)
    {
        delay = TimeSpan.Zero;

        var retryAfter = response.Headers.RetryAfter;
        if (retryAfter is null)
        {
            return false;
        }

        if (retryAfter.Delta is TimeSpan delta)
        {
            if (delta > TimeSpan.Zero)
            {
                delay = delta;
                return true;
            }

            return false;
        }

        if (retryAfter.Date is DateTimeOffset retryAt)
        {
            var computed = retryAt - DateTimeOffset.UtcNow;
            if (computed > TimeSpan.Zero)
            {
                delay = computed;
                return true;
            }
        }

        return false;
    }

    public static AsyncCircuitBreakerPolicy<HttpResponseMessage> CreateCircuitBreakerPolicy(
        int handledEventsAllowedBeforeBreaking = CircuitBreakerFailuresBeforeBreak,
        TimeSpan? durationOfBreak = null)
    {
        return Policy
            .Handle<HttpRequestException>()
            .Or<TimeoutRejectedException>()
            .OrResult<HttpResponseMessage>(r => !r.IsSuccessStatusCode)
            .CircuitBreakerAsync<HttpResponseMessage>(
                handledEventsAllowedBeforeBreaking: handledEventsAllowedBeforeBreaking,
                durationOfBreak: durationOfBreak ?? CircuitBreakerBreakDuration);
    }

    public static IAsyncPolicy<HttpResponseMessage> CreateTimeoutPolicy(TimeSpan? timeout = null)
    {
        return Policy.TimeoutAsync<HttpResponseMessage>(timeout ?? RequestTimeout);
    }
}