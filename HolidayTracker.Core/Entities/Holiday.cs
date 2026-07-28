namespace HolidayTracker.Core.Entities;

public class Holiday
{
    public int Id { get; set; }
    
    public string CountryCode { get; set; } = string.Empty;
    
    public DateOnly Date { get; set; }
    
    public string LocalName { get; set; } = string.Empty;

    public string EnglishName { get; set; } = string.Empty;
    
    public int DayOfWeek { get; set; } // 0 = Sunday, 6 = Saturday
    
    public bool IsWeekend { get; set; }

    public bool IsPublicHoliday { get; set; }

    public string TypesJson { get; set; } = "[]";
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
