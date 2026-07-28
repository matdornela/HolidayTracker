namespace HolidayTracker.Core.Extensions;

public static class HolidayTypeExtensions
{
    public static bool ContainsPublicHolidayType(this IEnumerable<string>? holidayTypes)
    {
        if (holidayTypes is null)
        {
            return false;
        }

        foreach (var holidayType in holidayTypes)
        {
            if (string.Equals(holidayType?.Trim(), "Public", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}