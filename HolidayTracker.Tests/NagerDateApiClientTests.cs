using System.Net;
using System.Text;
using HolidayTracker.Infrastructure.Clients;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace HolidayTracker.Tests;

public class NagerDateApiClientTests
{
    private readonly Mock<ILogger<NagerDateApiClient>> _loggerMock = new();

    [Fact]
    public async Task GetHolidaysAsync_NoContent_ReturnsEmpty()
    {
        var httpClient = new HttpClient(new StubHttpMessageHandler(_ =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent))));
        var client = new NagerDateApiClient(httpClient, _loggerMock.Object);

        var result = await client.GetHolidaysAsync("US", 2026);

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetHolidaysAsync_EmptyBody_ReturnsEmpty()
    {
        var httpClient = new HttpClient(new StubHttpMessageHandler(_ =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(string.Empty)
            })));
        var client = new NagerDateApiClient(httpClient, _loggerMock.Object);

        var result = await client.GetHolidaysAsync("US", 2026);

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetHolidaysAsync_ServiceUnavailable_RethrowsHttpRequestException()
    {
        var httpClient = new HttpClient(new StubHttpMessageHandler(_ =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable))));
        var client = new NagerDateApiClient(httpClient, _loggerMock.Object);

        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetHolidaysAsync("US", 2026));
    }

    [Fact]
    public async Task GetHolidaysAsync_TimeoutStyleHttpRequestException_Rethrows()
    {
        var timeoutException = new HttpRequestException("timeout", new TimeoutException("timed out"));
        var httpClient = new HttpClient(new StubHttpMessageHandler(_ => Task.FromException<HttpResponseMessage>(timeoutException)));
        var client = new NagerDateApiClient(httpClient, _loggerMock.Object);

        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetHolidaysAsync("US", 2026));
    }

    [Fact]
    public async Task GetHolidaysAsync_MalformedJson_ThrowsJsonException()
    {
        var httpClient = new HttpClient(new StubHttpMessageHandler(_ =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{ not-json", Encoding.UTF8, "application/json")
            })));
        var client = new NagerDateApiClient(httpClient, _loggerMock.Object);

        await Assert.ThrowsAsync<System.Text.Json.JsonException>(() => client.GetHolidaysAsync("US", 2026));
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
