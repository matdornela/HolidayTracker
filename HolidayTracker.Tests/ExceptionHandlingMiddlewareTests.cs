using System.Text.Json;
using HolidayTracker.Web.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace HolidayTracker.Tests;

public class ExceptionHandlingMiddlewareTests
{
    [Theory]
    [InlineData(typeof(ArgumentException), 400)]
    [InlineData(typeof(KeyNotFoundException), 404)]
    [InlineData(typeof(HttpRequestException), 503)]
    [InlineData(typeof(InvalidOperationException), 500)]
    public async Task InvokeAsync_MapsExceptionToExpectedStatusCode(Type exceptionType, int expectedStatusCode)
    {
        var middleware = new ExceptionHandlingMiddleware(
            _ => throw CreateException(exceptionType),
            new Mock<ILogger<ExceptionHandlingMiddleware>>().Object);

        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(context);

        Assert.Equal(expectedStatusCode, context.Response.StatusCode);

        context.Response.Body.Position = 0;
        using var reader = new StreamReader(context.Response.Body);
        var body = await reader.ReadToEndAsync();

        using var doc = JsonDocument.Parse(body);
        Assert.True(doc.RootElement.TryGetProperty("message", out _));
        Assert.True(doc.RootElement.TryGetProperty("statusCode", out var statusCode));
        Assert.Equal(expectedStatusCode, statusCode.GetInt32());
        Assert.True(doc.RootElement.TryGetProperty("timestamp", out _));
    }

    private static Exception CreateException(Type type)
    {
        if (type == typeof(ArgumentException))
        {
            return new ArgumentException("Invalid input");
        }

        if (type == typeof(KeyNotFoundException))
        {
            return new KeyNotFoundException("Not found");
        }

        if (type == typeof(HttpRequestException))
        {
            return new HttpRequestException("Service unavailable");
        }

        return new InvalidOperationException("Unexpected");
    }
}
