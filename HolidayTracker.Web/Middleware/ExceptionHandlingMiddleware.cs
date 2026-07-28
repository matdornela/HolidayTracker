namespace HolidayTracker.Web.Middleware;

using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging;

/// <summary>
/// Global exception handling middleware that catches unhandled exceptions
/// and returns appropriate HTTP responses with structured error details.
/// </summary>
public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception in request: {Path}", context.Request.Path);
            await HandleExceptionAsync(context, ex);
        }
    }

    private static Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = HttpStatusCode.InternalServerError.GetHashCode();

        var response = new ErrorResponse
        {
            Message = "An unexpected error occurred",
            StatusCode = context.Response.StatusCode,
            Timestamp = DateTime.UtcNow
        };

        if (exception is ArgumentException argEx)
        {
            context.Response.StatusCode = HttpStatusCode.BadRequest.GetHashCode();
            response.StatusCode = context.Response.StatusCode;
            response.Message = argEx.Message;
        }
        else if (exception is KeyNotFoundException)
        {
            context.Response.StatusCode = HttpStatusCode.NotFound.GetHashCode();
            response.StatusCode = context.Response.StatusCode;
            response.Message = "Resource not found";
        }
        else if (exception is HttpRequestException httpEx)
        {
            context.Response.StatusCode = HttpStatusCode.ServiceUnavailable.GetHashCode();
            response.StatusCode = context.Response.StatusCode;
            response.Message = "Service temporarily unavailable. Please try again later.";
        }

        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        var json = JsonSerializer.Serialize(response, options);

        return context.Response.WriteAsync(json);
    }
}

public class ErrorResponse
{
    public string Message { get; set; } = string.Empty;
    public int StatusCode { get; set; }
    public DateTime Timestamp { get; set; }
}
