using System.Net;
using System.Text;
using HolidayTracker.Infrastructure.Clients;
using Microsoft.Extensions.Logging;
using Moq;
using Polly.Timeout;
using Xunit;
using System.Linq;

namespace HolidayTracker.Tests;

[Trait("Category", TestCategories.Unit)]
public class NagerDateApiClientTests
{
    private readonly Mock<ILogger<NagerDateApiClient>> _loggerMock = new();

    [Fact]
    public async Task GetHolidaysAsync_UsesV3EndpointPath()
    {
        // Arrange
        Uri? requestUri = null;
        var httpClient = new HttpClient(new StubHttpMessageHandler(request =>
        {
            requestUri = request.RequestUri;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("[]", Encoding.UTF8, "application/json")
            });
        }));
        var client = new NagerDateApiClient(httpClient, _loggerMock.Object);

        // Act
        _ = await client.GetHolidaysAsync("US", 2026);

        // Assert
        Assert.NotNull(requestUri);
        Assert.Equal("https://date.nager.at/api/v3/PublicHolidays/2026/US", requestUri!.ToString());
    }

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
    public async Task GetHolidaysAsync_TooManyRequests_RethrowsHttpRequestExceptionWith429()
    {
        var httpClient = new HttpClient(new StubHttpMessageHandler(_ =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.TooManyRequests))));
        var client = new NagerDateApiClient(httpClient, _loggerMock.Object);

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => client.GetHolidaysAsync("US", 2026));

        Assert.Equal(HttpStatusCode.TooManyRequests, ex.StatusCode);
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
    public async Task GetHolidaysAsync_PollyTimeout_ThrowsServiceUnavailableHttpRequestException()
    {
        var httpClient = new HttpClient(new StubHttpMessageHandler(_ =>
            Task.FromException<HttpResponseMessage>(new TimeoutRejectedException("timed out"))));
        var client = new NagerDateApiClient(httpClient, _loggerMock.Object);

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => client.GetHolidaysAsync("US", 2026));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, ex.StatusCode);
        Assert.IsType<TimeoutRejectedException>(ex.InnerException);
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

    [Fact]
        public async Task GetHolidaysAsync_DeserializesTypes()
    {
        var payload = """
            [
              {
                                "date": "2026-01-01",
                                "localName": "New Year's Day",
                                "name": "New Year",
                "types": ["Public", "Bank"]
              }
            ]
            """;

        var httpClient = new HttpClient(new StubHttpMessageHandler(_ =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(payload, Encoding.UTF8, "application/json")
            })));
        var client = new NagerDateApiClient(httpClient, _loggerMock.Object);

        var result = (await client.GetHolidaysAsync("US", 2026)).ToList();

        Assert.Single(result);
        Assert.Equal("New Year's Day", result[0].localName);
        Assert.Equal(new[] { "Public", "Bank" }, result[0].types);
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



