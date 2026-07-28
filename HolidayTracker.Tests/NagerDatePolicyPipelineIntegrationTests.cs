using System.Net;
using HolidayTracker.Core.Interfaces;
using HolidayTracker.Infrastructure.Clients;
using HolidayTracker.Infrastructure.Resilience;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace HolidayTracker.Tests;

[Trait("Category", TestCategories.Integration)]
public class NagerDatePolicyPipelineIntegrationTests
{
    [Fact]
    public async Task GetHolidaysAsync_WhenConsecutive429Responses_OpensCircuitAndShortCircuitsNextCall()
    {
        // Arrange
        var handler = new CountingStubHttpMessageHandler(() =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
            response.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromSeconds(1));
            return response;
        });

        var services = new ServiceCollection();
        services.AddLogging();
        services
            .AddHttpClient<INagerDateApiClient, NagerDateApiClient>()
            .ConfigurePrimaryHttpMessageHandler(() => handler)
            .AddPolicyHandler(NagerDateResiliencePolicies.CreateRetryPolicy(sleepDurationProvider: _ => TimeSpan.Zero))
            .AddPolicyHandler(NagerDateResiliencePolicies.CreateCircuitBreakerPolicy(
                handledEventsAllowedBeforeBreaking: 3,
                durationOfBreak: TimeSpan.FromMinutes(1)))
            .AddPolicyHandler(NagerDateResiliencePolicies.CreateTimeoutPolicy(TimeSpan.FromSeconds(2)));

        using var provider = services.BuildServiceProvider();
        var client = provider.GetRequiredService<INagerDateApiClient>();

        // Act - first call causes 429 retries then circuit opens and bubbles as 503
        var firstException = await Assert.ThrowsAsync<HttpRequestException>(() => client.GetHolidaysAsync("US", 2026));

        // Act - second call should be short-circuited immediately by open breaker
        var secondException = await Assert.ThrowsAsync<HttpRequestException>(() => client.GetHolidaysAsync("US", 2026));

        // Assert
        Assert.Equal(HttpStatusCode.ServiceUnavailable, firstException.StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, secondException.StatusCode);
        Assert.Equal(3, handler.CallCount);
    }

    private sealed class CountingStubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpResponseMessage> _responseFactory;
        private int _callCount;

        public int CallCount => _callCount;

        public CountingStubHttpMessageHandler(Func<HttpResponseMessage> responseFactory)
        {
            _responseFactory = responseFactory;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _callCount);
            return Task.FromResult(_responseFactory());
        }
    }
}