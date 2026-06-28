namespace HolidayTracker.Core.Entities;

public class HolidayIngestionCheckpoint
{
    public string CountryCode { get; set; } = string.Empty;
    public int NextYearToIngest { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
