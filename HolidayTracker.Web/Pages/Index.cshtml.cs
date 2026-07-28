using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Configuration;
using HolidayTracker.Core.Constants;
using System.Text.Json.Serialization;

namespace HolidayTracker.Web.Pages;

public class IndexModel : PageModel
{
    private const int MinimumSupportedYear = 1980;
    private const string ServiceUnavailableMessage = "Service temporarily unavailable. Please try again later.";
    private const string GenericLoadErrorMessage = "Failed to load holiday data. Please try again.";
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<IndexModel> _logger;
    private readonly IConfiguration _configuration;
    private HttpClient? _apiClient;

    [BindProperty(SupportsGet = true)]
    public string? SelectedCountry { get; set; }

    [BindProperty(SupportsGet = true)]
    public int SelectedLeaderboardYear { get; set; } = DateTime.UtcNow.Year;

    [BindProperty(SupportsGet = true)]
    public int SelectedSharedYear { get; set; } = DateTime.UtcNow.Year;

    [BindProperty(SupportsGet = true)]
    public string? SelectedCountry1 { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? SelectedCountry2 { get; set; }

    public List<LastCelebratedHolidayDto> LastHolidays { get; set; } = new();
    public List<WeekdayHolidayCountDto> WeekdayLeaderboard { get; set; } = new();
    public List<SharedHolidayDto> SharedHolidays { get; set; } = new();
    public List<int> AvailableYears { get; set; } = new();
    public List<CountryDto> AvailableCountries { get; set; } = new();
    public string? Error { get; set; }

    public IndexModel(IHttpClientFactory httpClientFactory, ILogger<IndexModel> logger, IConfiguration configuration)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
        _configuration = configuration;
    }

    public async Task OnGetAsync()
    {
        try
        {
            // Read maximum year from configuration (default 2070)
            var maximumSupportedYear = int.TryParse(
                _configuration["Ingestion:MaximumYear"], 
                out var configMax) 
                ? configMax 
                : 2070;

            if (SelectedLeaderboardYear < MinimumSupportedYear || SelectedLeaderboardYear > maximumSupportedYear)
            {
                SelectedLeaderboardYear = DateTime.UtcNow.Year;
            }

            if (SelectedSharedYear < MinimumSupportedYear || SelectedSharedYear > maximumSupportedYear)
            {
                SelectedSharedYear = DateTime.UtcNow.Year;
            }

            AvailableYears = Enumerable
                .Range(MinimumSupportedYear, maximumSupportedYear - MinimumSupportedYear + 1)
                .Reverse()
                .ToList();

            AvailableCountries = SupportedCountries.Codes
                .OrderBy(code => code)
                .Select(code => new CountryDto
                {
                    Code = code,
                    CommonName = CountryNames.GetName(code)
                })
                .ToList();

            _apiClient = CreateApiClient();

            // Load last 3 holidays if country selected
            if (!string.IsNullOrWhiteSpace(SelectedCountry))
            {
                await LoadLastHolidaysAsync(SelectedCountry);
            }

            // Load weekday leaderboard for configured countries
            await LoadWeekdayLeaderboardAsync();

            // Load shared holidays if both countries selected
            if (!string.IsNullOrWhiteSpace(SelectedCountry1) && !string.IsNullOrWhiteSpace(SelectedCountry2))
            {
                await LoadSharedHolidaysAsync(SelectedCountry1, SelectedCountry2);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading holiday data");
            Error = GenericLoadErrorMessage;
        }
    }

    private async Task LoadLastHolidaysAsync(string countryCode)
    {
        try
        {
            var response = await _apiClient!.GetAsync($"api/holidays/last-3/{countryCode}");
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                var holidays = System.Text.Json.JsonSerializer.Deserialize<List<LastCelebratedHolidayDto>>(
                    content,
                    new System.Text.Json.JsonSerializerOptions { PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase });
                LastHolidays = holidays ?? new();
            }
            else
            {
                _logger.LogWarning("Failed to fetch last holidays: {StatusCode}", response.StatusCode);
                await SetErrorFromApiResponseAsync(response);
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "Holiday API is unavailable while loading last holidays for {CountryCode}", countryCode);
            SetErrorIfEmpty(ServiceUnavailableMessage);
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogWarning(ex, "Holiday API request timed out while loading last holidays for {CountryCode}", countryCode);
            SetErrorIfEmpty(ServiceUnavailableMessage);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading last holidays for {CountryCode}", countryCode);
            SetErrorIfEmpty(GenericLoadErrorMessage);
        }
    }

    private async Task LoadWeekdayLeaderboardAsync()
    {
        try
        {
            var countries = _configuration["Dashboard:WeekdayLeaderboardCountries"];
            if (string.IsNullOrWhiteSpace(countries))
            {
                _logger.LogWarning("Dashboard:WeekdayLeaderboardCountries is not configured; skipping weekday leaderboard request.");
                WeekdayLeaderboard = new();
                return;
            }

            var response = await _apiClient!.GetAsync($"api/holidays/weekday-count/{SelectedLeaderboardYear}?countryCodes={countries}");
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                var leaderboard = System.Text.Json.JsonSerializer.Deserialize<List<WeekdayHolidayCountDto>>(
                    content,
                    new System.Text.Json.JsonSerializerOptions { PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase });
                WeekdayLeaderboard = leaderboard ?? new();
            }
            else
            {
                _logger.LogWarning("Failed to fetch weekday leaderboard: {StatusCode}", response.StatusCode);
                await SetErrorFromApiResponseAsync(response);
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "Holiday API is unavailable while loading weekday leaderboard for year {Year}", SelectedLeaderboardYear);
            SetErrorIfEmpty(ServiceUnavailableMessage);
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogWarning(ex, "Holiday API request timed out while loading weekday leaderboard for year {Year}", SelectedLeaderboardYear);
            SetErrorIfEmpty(ServiceUnavailableMessage);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading weekday leaderboard for year {Year}", SelectedLeaderboardYear);
            SetErrorIfEmpty(GenericLoadErrorMessage);
        }
    }

    private async Task LoadSharedHolidaysAsync(string country1, string country2)
    {
        try
        {
            var response = await _apiClient!.GetAsync($"api/holidays/shared/{SelectedSharedYear}/{country1}/{country2}");
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                var shared = System.Text.Json.JsonSerializer.Deserialize<List<SharedHolidayDto>>(
                    content,
                    new System.Text.Json.JsonSerializerOptions { PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase });
                SharedHolidays = shared ?? new();
            }
            else
            {
                _logger.LogWarning("Failed to fetch shared holidays: {StatusCode}", response.StatusCode);
                await SetErrorFromApiResponseAsync(response);
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "Holiday API is unavailable while loading shared holidays for {Country1} and {Country2}", country1, country2);
            SetErrorIfEmpty(ServiceUnavailableMessage);
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogWarning(ex, "Holiday API request timed out while loading shared holidays for {Country1} and {Country2}", country1, country2);
            SetErrorIfEmpty(ServiceUnavailableMessage);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading shared holidays for {Country1} and {Country2}", country1, country2);
            SetErrorIfEmpty(GenericLoadErrorMessage);
        }
    }

    private async Task SetErrorFromApiResponseAsync(HttpResponseMessage response)
    {
        if (response.StatusCode == System.Net.HttpStatusCode.ServiceUnavailable)
        {
            var message = await TryReadApiErrorMessageAsync(response) ?? ServiceUnavailableMessage;
            SetErrorIfEmpty(message);
            return;
        }

        SetErrorIfEmpty(GenericLoadErrorMessage);
    }

    private static async Task<string?> TryReadApiErrorMessageAsync(HttpResponseMessage response)
    {
        try
        {
            var content = await response.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(content))
            {
                return null;
            }

            using var json = System.Text.Json.JsonDocument.Parse(content);
            if (json.RootElement.TryGetProperty("message", out var messageProperty)
                && messageProperty.ValueKind == System.Text.Json.JsonValueKind.String)
            {
                var value = messageProperty.GetString();
                return string.IsNullOrWhiteSpace(value) ? null : value;
            }

            return null;
        }
        catch
        {
            return null;
        }
    }

    private void SetErrorIfEmpty(string message)
    {
        if (string.IsNullOrWhiteSpace(Error))
        {
            Error = message;
        }
    }

    private HttpClient CreateApiClient()
    {
        var client = _httpClientFactory.CreateClient();
        client.BaseAddress = new Uri($"{Request.Scheme}://{Request.Host}/");
        return client;
    }
}

public class LastCelebratedHolidayDto
{
    public DateOnly Date { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class WeekdayHolidayCountDto
{
    public string CountryCode { get; set; } = string.Empty;

    [JsonPropertyName("numberOfNonWeekendPublicHolidays")]
    public int Count { get; set; }
}

public class SharedHolidayDto
{
    public DateOnly Date { get; set; }
    public string FirstLocalNameCountry { get; set; } = string.Empty;
    public string SecondLocalNameCountry { get; set; } = string.Empty;
}

public class CountryDto
{
    public string Code { get; set; } = string.Empty;
    public string CommonName { get; set; } = string.Empty;
}

