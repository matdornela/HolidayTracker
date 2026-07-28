using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace HolidayTracker.Tests;

[Trait("Category", TestCategories.Integration)]
public class DashboardResilienceTests
{
    [Theory]
    [InlineData("service-unavailable")]
    [InlineData("timeout")]
    public async Task Index_WhenApiCannotBeReached_ShowsFallbackMessage(string failureMode)
    {
        await using var factory = new DashboardFailureWebApplicationFactory(CreateFailureException(failureMode));
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/?selectedCountry=US");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Service temporarily unavailable. Please try again later.", html);
        Assert.Contains("Holiday Dashboard", html);
    }

    [Fact]
    public async Task Index_WhenApiReturnsServiceUnavailable_ShowsApiProvidedMessage()
    {
        await using var factory = new DashboardFailureWebApplicationFactory(
            new HttpRequestException("Service unavailable"),
            new StubHttpMessageHandler(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
            {
                Content = new StringContent("{\"message\":\"Service temporarily unavailable. Please try again later.\"}")
            })));

        using var client = factory.CreateClient();

        var response = await client.GetAsync("/?selectedCountry=US");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Service temporarily unavailable. Please try again later.", html);
    }

    private static Exception CreateFailureException(string failureMode)
    {
        return failureMode switch
        {
            "service-unavailable" => new HttpRequestException("Service unavailable"),
            "timeout" => new TaskCanceledException("Request timed out"),
            _ => throw new ArgumentOutOfRangeException(nameof(failureMode), failureMode, "Unsupported failure mode")
        };
    }

    private sealed class DashboardFailureWebApplicationFactory : WebApplicationFactory<Program>
    {
        private readonly Exception _failureException;
        private readonly HttpMessageHandler? _customHandler;

        public DashboardFailureWebApplicationFactory(Exception failureException, HttpMessageHandler? customHandler = null)
        {
            _failureException = failureException;
            _customHandler = customHandler;
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IHttpClientFactory>();

                var handler = _customHandler ?? new StubHttpMessageHandler(_ => Task.FromException<HttpResponseMessage>(_failureException));
                services.AddSingleton<IHttpClientFactory>(new SingleClientFactory(new HttpClient(handler)));
            });
        }
    }

    private sealed class SingleClientFactory : IHttpClientFactory
    {
        private readonly HttpClient _client;

        public SingleClientFactory(HttpClient client)
        {
            _client = client;
        }

        public HttpClient CreateClient(string name)
        {
            return _client;
        }
    }

    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, Task<HttpResponseMessage>> _handler;

        public StubHttpMessageHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> handler)
        {
            _handler = handler;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return _handler(request);
        }
    }
}
