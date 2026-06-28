using Microsoft.EntityFrameworkCore;
using Hangfire;
using Hangfire.SqlServer;
using HolidayTracker.Infrastructure.Data;
using HolidayTracker.Infrastructure.Services;
using HolidayTracker.Infrastructure.Jobs;
using HolidayTracker.Infrastructure.Clients;
using HolidayTracker.Core.Interfaces;
using HolidayTracker.Core.Options;
using HolidayTracker.Web.Middleware;
using Polly;
using Polly.CircuitBreaker;
using Polly.Retry;
using Serilog;

var builder = WebApplication.CreateBuilder(args);
var isTesting = builder.Environment.IsEnvironment("Testing");
var applyMigrationsOnStartup = builder.Configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup");

builder.Host.UseSerilog((context, loggerConfiguration) =>
{
    loggerConfiguration
        .ReadFrom.Configuration(context.Configuration)
        .Enrich.FromLogContext();
});

// ============================================
// Configuration
// ============================================
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

// ============================================
// Logging
// ============================================
builder.Logging.ClearProviders();

// ============================================
// Add Services
// ============================================

// DbContext
builder.Services.AddDbContext<HolidayTrackerDbContext>(options =>
    options.UseSqlServer(connectionString,
        sqlOptions => sqlOptions.CommandTimeout(300)));

// Add Controllers for REST API
builder.Services.AddControllers();

// Swagger/OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Razor Pages
builder.Services.AddRazorPages();

// Memory Cache
builder.Services.AddMemoryCache();

// Ingestion options
builder.Services.Configure<IngestionOptions>(
    builder.Configuration.GetSection(IngestionOptions.SectionName));

// ============================================
// Polly Resilience Policies
// ============================================
var retryPolicy = Policy
    .Handle<HttpRequestException>()
    .Or<TimeoutException>()
    .OrResult<HttpResponseMessage>(r => !r.IsSuccessStatusCode)
    .WaitAndRetryAsync<HttpResponseMessage>(
        retryCount: 3,
        sleepDurationProvider: attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt)));

var circuitBreakerPolicy = Policy
    .Handle<HttpRequestException>()
    .OrResult<HttpResponseMessage>(r => !r.IsSuccessStatusCode)
    .CircuitBreakerAsync<HttpResponseMessage>(
        handledEventsAllowedBeforeBreaking: 3,
        durationOfBreak: TimeSpan.FromSeconds(30));

var timeoutPolicy = Policy.TimeoutAsync<HttpResponseMessage>(TimeSpan.FromSeconds(10));

// HttpClient with Polly - combine policies
builder.Services.AddHttpClient<INagerDateApiClient, NagerDateApiClient>()
    .AddPolicyHandler(retryPolicy)
    .AddPolicyHandler(circuitBreakerPolicy)
    .AddPolicyHandler(timeoutPolicy);

// ============================================
// Dependency Injection
// ============================================
builder.Services.AddScoped<HolidayQueryService>();
builder.Services.AddScoped<IHolidayQueryService>(sp => sp.GetRequiredService<HolidayQueryService>());
builder.Services.AddScoped<IHolidayIngestionService, HolidayIngestionService>();
builder.Services.AddScoped<HolidayIngestionJob>();
builder.Services.AddScoped<HolidayBackfillJob>();

// ============================================
// Hangfire Configuration
// ============================================
if (!isTesting)
{
    builder.Services.AddHangfire((config) =>
        config
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UseSqlServerStorage(connectionString,
                new SqlServerStorageOptions
                {
                    CommandBatchMaxTimeout = TimeSpan.FromMinutes(5),
                    SlidingInvisibilityTimeout = TimeSpan.FromMinutes(5),
                    QueuePollInterval = TimeSpan.FromSeconds(15),
                    UseRecommendedIsolationLevel = true,
                    DisableGlobalLocks = true
                }));

    builder.Services.AddHangfireServer();
}

// ============================================
// Build Application
// ============================================
var app = builder.Build();

// ============================================
// Middleware Pipeline
// ============================================

// Global exception handling middleware
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

if (!isTesting)
{
    app.UseHttpsRedirection();
}
app.UseStaticFiles();

// Hangfire Dashboard (accessible at /hangfire)
if (!isTesting)
{
    app.UseHangfireDashboard();
}

app.UseRouting();
app.UseAuthorization();

app.MapControllers();
app.MapRazorPages();

if (!isTesting)
{
    if (applyMigrationsOnStartup)
    {
        app.Logger.LogInformation("Startup step: beginning database migration");
        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HolidayTrackerDbContext>();
            await db.Database.MigrateAsync();
        }

        app.Logger.LogInformation("Startup step: database migration completed");
    }
    else
    {
        app.Logger.LogInformation("Startup step: database migration skipped (Database:ApplyMigrationsOnStartup=false)");
    }

    // ============================================
    // Hangfire Job Scheduling
    // ============================================
    app.Logger.LogInformation("Startup step: configuring Hangfire recurring jobs");
    using (var scope = app.Services.CreateScope())
    {
        var recurringJobManager = scope.ServiceProvider.GetRequiredService<IRecurringJobManager>();
        var ingestionOptions = scope.ServiceProvider
            .GetRequiredService<Microsoft.Extensions.Options.IOptions<IngestionOptions>>()
            .Value;

        // Schedule ingestion job to run once a month (first day of month at 2 AM UTC)
        recurringJobManager.AddOrUpdate<HolidayIngestionJob>(
            "holiday-ingestion-monthly",
            job => job.ExecuteAsync(),
            Cron.Monthly(1, 2),
            new RecurringJobOptions
            {
                TimeZone = TimeZoneInfo.Utc
            });

        if (ingestionOptions.BackfillEnabled)
        {
            recurringJobManager.AddOrUpdate<HolidayBackfillJob>(
                "holiday-backfill-minutely",
                job => job.ExecuteAsync(),
                Cron.Minutely(),  // Every minute
                new RecurringJobOptions
                {
                    TimeZone = TimeZoneInfo.Utc
                });
        }

        // Trigger the registered recurring job once on startup
        app.Logger.LogInformation("Startup step: triggering initial holiday ingestion job");
        recurringJobManager.Trigger("holiday-ingestion-monthly");
    }
    app.Logger.LogInformation("Startup step: Hangfire job configuration completed");
}

app.Run();

public partial class Program
{
}
