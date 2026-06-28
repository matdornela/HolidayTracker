namespace HolidayTracker.Core.Options;

public class IngestionOptions
{
    public const string SectionName = "Ingestion";

    public int MinimumYear { get; set; } = 1980;
    public int MaximumYear { get; set; } = 2070;
    public int RollingYearsPast { get; set; } = 1;
    public int RollingYearsFuture { get; set; } = 3;
    public bool BackfillEnabled { get; set; } = false;
    public int BackfillYearsPerRun { get; set; } = 2;
    public int BackfillCountriesPerRun { get; set; } = 5;
    public int DelayBetweenCallsMs { get; set; } = 50;
}
