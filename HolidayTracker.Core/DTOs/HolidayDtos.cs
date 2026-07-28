namespace HolidayTracker.Core.DTOs;

using System.Text.Json.Serialization;

public class HolidayDto
{
    public DateOnly Date { get; set; }
    public string LocalName { get; set; } = string.Empty;
    public string EnglishName { get; set; } = string.Empty;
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

public class NagerDateApiResponse
{
    public DateOnly date { get; set; }
    public string localName { get; set; } = string.Empty;
    public string name { get; set; } = string.Empty;
    public List<string> types { get; set; } = new();
}
