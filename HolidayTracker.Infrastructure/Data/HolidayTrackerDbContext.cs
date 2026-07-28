namespace HolidayTracker.Infrastructure.Data;

using Microsoft.EntityFrameworkCore;
using HolidayTracker.Core.Entities;

public class HolidayTrackerDbContext : DbContext
{
    public HolidayTrackerDbContext(DbContextOptions<HolidayTrackerDbContext> options) : base(options)
    {
    }

    public DbSet<Holiday> Holidays { get; set; } = null!;
    public DbSet<HolidayIngestionCheckpoint> HolidayIngestionCheckpoints { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure Holiday entity
        modelBuilder.Entity<Holiday>(entity =>
        {
            entity.HasKey(e => e.Id)
                .IsClustered(false);

            entity.HasIndex(e => new { e.CountryCode, e.Date })
                .IncludeProperties(e => new { e.LocalName, e.IsPublicHoliday, e.IsWeekend })
                .IsClustered()
                .HasDatabaseName("IX_Holiday_CountryCode_Date_Clustered");

            entity.HasIndex(e => new { e.Date, e.CountryCode })
                .IncludeProperties(e => e.LocalName)
                .HasDatabaseName("IX_Holiday_Date_CountryCode");

            entity.HasIndex(e => new { e.CountryCode, e.IsPublicHoliday, e.IsWeekend, e.Date })
                .HasFilter("[IsPublicHoliday] = 1 AND [IsWeekend] = 0")
                .HasDatabaseName("IX_Holiday_PublicWeekday_Country_Flags_Date");

            entity.HasIndex(e => new { e.CountryCode, e.Date, e.LocalName })
                .IsUnique()
                .HasDatabaseName("UX_Holiday_CountryCode_Date_LocalName");

            entity.Property(e => e.CountryCode)
                .IsRequired()
                .HasMaxLength(2);

            entity.Property(e => e.LocalName)
                .IsRequired()
                .HasMaxLength(255);

            entity.Property(e => e.EnglishName)
                .IsRequired()
                .HasMaxLength(255);

            entity.Property(e => e.Date)
                .HasColumnType("date")
                .IsRequired();

            entity.Property(e => e.DayOfWeek)
                .IsRequired();

            entity.Property(e => e.IsWeekend)
                .IsRequired();

            entity.Property(e => e.IsPublicHoliday)
                .IsRequired();

            entity.Property(e => e.TypesJson)
                .IsRequired();

            entity.Property(e => e.CreatedAt)
                .IsRequired();
        });

        modelBuilder.Entity<HolidayIngestionCheckpoint>(entity =>
        {
            entity.HasKey(e => e.CountryCode)
                .IsClustered(false);

            entity.Property(e => e.CountryCode)
                .IsRequired()
                .HasMaxLength(2);

            entity.Property(e => e.NextYearToIngest)
                .IsRequired();

            entity.Property(e => e.UpdatedAt)
                .IsRequired();
        });
    }
}
