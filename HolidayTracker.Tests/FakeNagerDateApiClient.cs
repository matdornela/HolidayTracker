using HolidayTracker.Core.DTOs;
using HolidayTracker.Core.Interfaces;

namespace HolidayTracker.Tests;

public sealed class FakeNagerDateApiClient : INagerDateApiClient
{
    private readonly Dictionary<(string CountryCode, int Year), Func<CancellationToken, Task<IEnumerable<NagerDateApiResponse>>>> _handlers = new();
    private Func<string, int, CancellationToken, Task<IEnumerable<NagerDateApiResponse>>> _defaultHandler =
        (_, _, _) => Task.FromResult<IEnumerable<NagerDateApiResponse>>(Array.Empty<NagerDateApiResponse>());

    public List<(string CountryCode, int Year)> Calls { get; } = new();

    public void SetupResponse(string countryCode, int year, IEnumerable<NagerDateApiResponse> response)
    {
        var snapshot = response.ToArray();
        _handlers[(Normalize(countryCode), year)] =
            _ => Task.FromResult<IEnumerable<NagerDateApiResponse>>(snapshot);
    }

    public void SetupException(string countryCode, int year, Exception exception)
    {
        _handlers[(Normalize(countryCode), year)] = _ => Task.FromException<IEnumerable<NagerDateApiResponse>>(exception);
    }

    public void SetDefaultResponse(IEnumerable<NagerDateApiResponse> response)
    {
        var snapshot = response.ToArray();
        _defaultHandler = (_, _, _) => Task.FromResult<IEnumerable<NagerDateApiResponse>>(snapshot);
    }

    public void SetDefaultException(Exception exception)
    {
        _defaultHandler = (_, _, _) => Task.FromException<IEnumerable<NagerDateApiResponse>>(exception);
    }

    public Task<IEnumerable<NagerDateApiResponse>> GetHolidaysAsync(string countryCode, int year, CancellationToken cancellationToken = default)
    {
        var normalizedCode = Normalize(countryCode);
        Calls.Add((normalizedCode, year));

        if (_handlers.TryGetValue((normalizedCode, year), out var handler))
        {
            return handler(cancellationToken);
        }

        return _defaultHandler(normalizedCode, year, cancellationToken);
    }

    private static string Normalize(string countryCode)
    {
        return countryCode.ToUpperInvariant();
    }
}