namespace HolidayTracker.Core.DTOs;

public class HolidayDto
{
    public DateTime Date { get; set; }
    public string LocalName { get; set; } = string.Empty;
    public string EnglishName { get; set; } = string.Empty;
}

public class LastCelebratedHolidayDto
{
    public DateTime Date { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class WeekdayHolidayCountDto
{
    public string CountryCode { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class SharedHolidayDto
{
    public DateTime Date { get; set; }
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
    public DateTime date { get; set; }
    public string localName { get; set; } = string.Empty;
    public string name { get; set; } = string.Empty;
}
