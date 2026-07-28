using System.Text.Json;
using HolidayTracker.Web.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace HolidayTracker.Tests;

[Trait("Category", TestCategories.Unit)]
public class ExceptionHandlingMiddlewareTests
{
    [Theory]
    [InlineData(typeof(ArgumentException), 400, "Invalid input")]
    [InlineData(typeof(KeyNotFoundException), 404, "Resource not found")]
    [InlineData(typeof(HttpRequestException), 503, "Service temporarily unavailable. Please try again later.")]
    [InlineData(typeof(InvalidOperationException), 500, "An unexpected error occurred")]
    public async Task InvokeAsync_MapsExceptionToExpectedStatusCodeAndMessage(
        Type exceptionType,
        int expectedStatusCode,
        string expectedMessage)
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
        Assert.True(doc.RootElement.TryGetProperty("message", out var message));
        Assert.Equal(expectedMessage, message.GetString());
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
