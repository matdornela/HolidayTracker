# Holiday Tracker - Production-Ready .NET 8 Web Application

A comprehensive, production-ready .NET 8 Web API and Razor Pages application for tracking public holidays across multiple countries. This solution integrates with the **Nager.Date API** to fetch holiday data, uses **Entity Framework Core** for data persistence, **Hangfire** for background job scheduling, and provides both REST API and UI interfaces.

---

## 🏗️ Architecture Overview

This solution follows a **clean, layered architecture** with strict adherence to **SOLID design principles**:

### Project Structure

```
HolidayTracker.slnx
├── HolidayTracker.Core/              # Domain models, interfaces, DTOs
│   ├── Entities/                     # Holiday entity with pre-calculated fields
│   ├── Interfaces/                   # Service contracts (IHolidayQueryService, IHolidayIngestionService, INagerDateApiClient)
│   └── DTOs/                         # Data transfer objects for API responses
│
├── HolidayTracker.Infrastructure/    # Data access, external integrations, services
│   ├── Data/                         # DbContext, EF Core configuration
│   ├── Clients/                      # NagerDateApiClient (HttpClient wrapper)
│   ├── Services/                     # Query and Ingestion services (write-side/read-side separation)
│   ├── Jobs/                         # Hangfire background job
│   └── Migrations/                   # EF Core database migrations
│
├── HolidayTracker.Web/               # ASP.NET Core web application
│   ├── Controllers/                  # REST API endpoints
│   ├── Pages/                        # Razor Pages (Index, Privacy, etc.)
│   ├── Middleware/                   # Global exception handling
│   ├── appsettings.json              # Configuration
│   └── Program.cs                    # Application startup and DI configuration
│
└── HolidayTracker.Tests/             # Unit and API tests
    ├── HolidayQueryServiceTests.cs
    ├── HolidayQueryServiceSqliteIntegrationTests.cs
    ├── HolidayIngestionServiceTests.cs
    ├── NagerDateApiClientTests.cs
    ├── ExceptionHandlingMiddlewareTests.cs
    ├── HolidaysApiTests.cs
```

### Design Principles

- **Single Responsibility (SRP)**: Each service handles one concern (ingestion, querying, external API communication)
- **Dependency Inversion (DIP)**: High-level modules depend on abstractions (interfaces), not concrete implementations
- **Interface Segregation (ISP)**: Read-side (query) and write-side (ingestion) interfaces are separate
- **Open/Closed Principle**: Extensible through dependency injection
- **Liskov Substitution**: Services implement interfaces consistently

---

## 📋 Prerequisites

### System Requirements

- **Operating System**: Windows 10+, macOS, or Linux
- **.NET 8 SDK**: [Download](https://dotnet.microsoft.com/download/dotnet/8.0)
- **SQL Server**: MSSQL Server 2019+ (Developer, Express, or Standard)
- **Visual Studio Code** or **Visual Studio 2022+** (recommended)


---

## 🚀 Local Setup & Installation

### Step 1: Clone the Repository

```bash
git clone <repository-url>
cd HolidayTracker
```

### Step 2: Restore NuGet Packages

```bash
dotnet restore
```

### Step 3: Configure Database Connection

The default local connection string in `HolidayTracker.Web/appsettings.json` works out of the box for local SQL Server.

Only update the connection string if your SQL Server instance differs from the default local setup:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=HolidayTrackerDb;Trusted_Connection=true;TrustServerCertificate=true;"
  }
}
```

### Step 4: Run Database Migrations

The application automatically applies migrations on startup. To manually run migrations:

```bash
cd HolidayTracker.Web
dotnet ef database update --project ../HolidayTracker.Infrastructure
```

This creates and updates the `Holidays` and `HolidayIngestionCheckpoints` tables, with:
- Clustered composite index on `(CountryCode, Date)` for optimized range queries
- Non-clustered index on `Year`
- Pre-calculated `DayOfWeek` (0-6) and `IsWeekend` boolean columns
- Ingestion checkpoint rows for resumable country/year backfill progress

### Step 5: Build the Solution

```bash
dotnet build
```

### Step 6: Run the Application

```bash
cd HolidayTracker.Web
dotnet run
```

The application starts at:
- **Web UI**: `https://localhost:5001`
- **Swagger UI**: `https://localhost:5001/swagger`
- **Hangfire Dashboard**: `https://localhost:5001/hangfire`

---

## 🌐 API Endpoints

All endpoints are fully documented in **Swagger UI** (`/swagger`).

### 1. Get Last 3 Celebrated Holidays

**Endpoint**: `GET /api/holidays/last-3/{countryCode}`

**Parameters**:
- `countryCode` (string): 2-letter ISO country code (e.g., `US`, `GB`, `DE`)

**Response**:
```json
[
  {
    "date": "2026-12-25T00:00:00Z",
    "name": "Christmas"
  },
  {
    "date": "2026-11-26T00:00:00Z",
    "name": "Thanksgiving"
  },
  {
    "date": "2026-07-04T00:00:00Z",
    "name": "Independence Day"
  }
]
```

**Example**:
```bash
curl https://localhost:5001/api/holidays/last-3/US
```

---

### 2. Get Weekday Holiday Count (Leaderboard)

**Endpoint**: `GET /api/holidays/weekday-count/{year}?countryCodes=US,GB,DE`

**Parameters**:
- `year` (integer): Year to query (`1980` to `2070`)
- `countryCodes` (query string): Comma-separated country codes

**Response** (sorted descending by count):
```json
[
  {
    "countryCode": "GB",
    "count": 8
  },
  {
    "countryCode": "US",
    "count": 6
  },
  {
    "countryCode": "DE",
    "count": 7
  }
]
```

**Example**:
```bash
curl "https://localhost:5001/api/holidays/weekday-count/2026?countryCodes=US,GB,DE,FR"
```

---

### 3. Get Shared Holidays Between Two Countries

**Endpoint**: `GET /api/holidays/shared/{year}/{countryCode1}/{countryCode2}`

**Parameters**:
- `year` (integer): Year to query (`1980` to `2070`)
- `countryCode1` (string): First country code
- `countryCode2` (string): Second country code

**Response**:
```json
[
  {
    "date": "2026-01-01T00:00:00Z",
    "firstLocalNameCountry": "New Year",
    "secondLocalNameCountry": "New Year's Day"
  }
]
```

**Example**:
```bash
curl https://localhost:5001/api/holidays/shared/2026/US/GB
```

---

## 🖥️ Razor Pages UI

Access the interactive dashboard at `https://localhost:5001/`

### Features

1. **Last 3 Celebrated Holidays Panel**
  - Select a country from a preloaded dropdown of all 151 Nager-supported countries
   - View the 3 most recent holidays
   - Displays date and holiday name

2. **Weekday Holiday Leaderboard**
   - Shows weekday holiday counts for configurable countries
   - Displays count of weekday (non-weekend) holidays
   - Sorted in descending order by count
   - Select a year to view different years

3. **Cross-Border Shared Holidays**
  - Select two different countries from preloaded dropdowns (all 151 available)
   - View all holidays celebrated in both countries
   - Displays local names for each country
   - Ordered chronologically

---

## 🔄 Background Job Scheduling (Hangfire)

### Hangfire Dashboard

Access the Hangfire dashboard at: `https://localhost:5001/hangfire`

### Scheduled Jobs

The application automatically schedules jobs:

- **Job Name**: `holiday-ingestion-monthly`
  - **Schedule**: First day of each month at 2:00 AM UTC
  - **Cron Expression**: `0 2 1 * *`
  - **Trigger**: Also runs once on application startup

- **Job Name**: `holiday-backfill-minutely`
  - **Schedule**: Every minute (when BackfillEnabled = true)
  - **Cron Expression**: `Cron.Minutely()`
  - **Purpose**: Historical backfill of holiday data for all countries (1980–2070)

### Job Details

The ingestion job:
1. Fetches holidays from Nager.Date API for all 151 supported countries
2. Uses a **short rolling window** (1 year past + 3 years ahead. If the current year is 2026, HollidayIngestionJob will preload years 2025, 2026, 2027, 2028 and 2029.)
3. Skips duplicate inserts if data already exists (idempotency)
4. Pre-calculates `DayOfWeek` and `IsWeekend` columns
5. Invalidates the memory cache after ingestion
6. Logs all operations for diagnostics

### View Job Execution

1. Navigate to `https://localhost:5001/hangfire`
2. Click **Recurring Jobs** to see scheduled tasks
3. Click **Succeeded Jobs** to view completed executions
4. Click **Failed Jobs** to troubleshoot errors

---

## 💾 Performance Optimizations

### 1. Database Indexing

**Clustered Index** on `(CountryCode, Date)`:
```sql
CREATE CLUSTERED INDEX IX_Holiday_CountryCode_Date_Clustered 
ON Holidays(CountryCode, Date)
```

This optimizes:
- Range scans by country and date range
- Queries for "last 3 holidays"
- Shared holidays intersection queries

**Additional Indexes**:
- `IX_Holiday_Year` - Quick year-based filtering
- `IX_Holiday_CountryCode` - Country-specific queries

### 2. Memory Caching (Cache-Aside Pattern)

All read operations use `IMemoryCache` with **24-hour expiration**:
- Last 3 holidays query
- Weekday holiday count
- Shared holidays query

Cache is automatically invalidated when new data is ingested.

### 3. Query Optimization

- `AsNoTracking()` on all read queries to avoid entity tracking overhead
- Composite queries avoid N+1 problems
- LINQ-to-SQL for efficient database execution


## 🧪 Testing

### Running Tests

```bash
# Run all tests
dotnet test

# Run specific test class
dotnet test --filter "ClassName=HolidayQueryServiceTests"

# Run with code coverage
dotnet test /p:CollectCoverage=true
```

## ⚠️ Known Behavior

- Holiday queries are eventually consistent while ingestion/backfill jobs are running.
- During this window, a country/year response may be partially populated until that slice finishes.
- Once the corresponding ingestion/backfill slice completes, subsequent queries return the full persisted result set for that slice.

## 🧭 Design Decisions 



1. **Deterministic query results**
  - For equivalent input data, endpoints return stable output ordering and values.
  - When multiple local names exist for one date, the query logic picks one representative name deterministically.

2. **Deduplication strategy by endpoint intent**
  - Last-3 holidays are deduplicated by date.
  - Weekday leaderboard counts distinct `(CountryCode, Date)` pairs, not names.
  - Shared holidays are reduced to one row per shared date before projection.

3. **Ingestion idempotency model**
  - Unique DB constraint on `(CountryCode, Date, LocalName)` enforces hard duplicate prevention.
  - Service pre-checks existing keys and skips already persisted rows.
  - Future improvement: if a unique-constraint conflict happens during a run, requery and retry only the remaining non-duplicate rows.

5. **Cache invalidation model**
  - Query results are cached by query-specific keys.
  - Country-scoped invalidation removes all keys that include the updated country.


### Test Coverage

- **HolidayQueryServiceTests.cs** (7 tests)
  - Last 3 holidays retrieval
  - Shared holidays logic
  - Cache behavior
  - Cache invalidation behavior

- **HolidayIngestionServiceTests.cs** (10 tests)
  - Data persistence
  - Idempotency (skip if exists)
  - Rolling window ingestion
  - Backfill slice bounds enforcement
  - Backfill disabled behavior
  - Duplicate payload deduplication
  - Multi-country handling

- **HolidaysApiTests.cs** (6 tests)
  - End-to-end API behavior and payload assertions
  - Invalid input handling for all endpoints

- **NagerDateApiClientTests.cs** (5 tests)
  - 204/empty-body handling
  - 503 and timeout-style exception paths
  - Malformed JSON behavior

- **ExceptionHandlingMiddlewareTests.cs** (4 scenarios)
  - Exception-to-status mapping (`400`, `404`, `503`, `500`)
  - Error response JSON contract validation

- **HolidayQueryServiceSqliteIntegrationTests.cs** (2 tests)
  - Relational-provider semantics for shared-date dedup
  - Weekday counting dedup by date

- **Total**: 34 automated tests

### Running Specific Tests

```bash
# Run all query service tests
dotnet test HolidayTracker.Tests --filter "HolidayQueryServiceTests"

# Run a specific test
dotnet test HolidayTracker.Tests --filter "Name~GetLast3Holidays_WithValidCountry"
```

---

## 🔒 Resilience & Error Handling

### Polly Retry Policies

The `HttpClient` for Nager.Date API includes:

1. **Retry Policy**: 3 attempts with exponential backoff (2^n seconds)
2. **Circuit Breaker**: Opens after 3 consecutive failures, waits 30 seconds
3. **Timeout Policy**: 10-second timeout per request

Configuration in `Program.cs`:
```csharp
var combinedPolicy = Policy.WrapAsync(retryPolicy, circuitBreakerPolicy, timeoutPolicy);
builder.Services.AddHttpClient<INagerDateApiClient, NagerDateApiClient>()
    .AddPolicyHandler(combinedPolicy);
```

### Global Exception Handling

All exceptions are caught by the `ExceptionHandlingMiddleware` and return appropriate HTTP responses:

- `ArgumentException` → `400 Bad Request`
- `KeyNotFoundException` → `404 Not Found`
- `HttpRequestException` → `503 Service Unavailable`
- All others → `500 Internal Server Error`

Response format:
```json
{
  "message": "Error description",
  "statusCode": 500,
  "timestamp": "2026-06-19T14:30:00Z"
}
```

## 🛠️ Technology Stack

| Component | Technology | Version |
|-----------|-----------|---------|
| **Runtime** | .NET | 8.0 |
| **Web Framework** | ASP.NET Core | 8.0 |
| **ORM** | Entity Framework Core | 8.0.8 |
| **Database** | SQL Server (MSSQL) | 2019+ |
| **Background Jobs** | Hangfire | 1.8.14 |
| **HTTP Client** | HttpClient + Polly | 8.0 |
| **Caching** | IMemoryCache | Built-in |
| **Testing** | xUnit | 2.9.0 |
| **Mocking** | Moq | 4.20.72 |
| **UI Styling** | Tailwind CSS | 3.x (CDN) |
| **API Documentation** | Swagger (Swashbuckle) | 6.5.0 |

---

## 📝 Logging

Structured logging is configured using `ILogger<T>` and emitted through **Serilog**.

```csharp
_logger.LogInformation("Retrieved {Count} holidays for {CountryCode}", count, countryCode);
_logger.LogError(ex, "Error ingesting holidays for {CountryCode} {Year}", countryCode, year);
```

Configure log levels in `appsettings.json`:
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  }
}
```

### Serilog + Seq (Local/Production-Like Monitoring)

The web app is configured to write structured events to Seq at `http://localhost:5341`.

Start Seq locally (Docker):

```bash
docker run --name seq -d \
  -e ACCEPT_EULA=Y \
  -p 5341:80 \
  -p 5342:5341 \
  datalust/seq
```

Then:
1. Start the app (`dotnet run`)
2. Open Seq UI at `http://localhost:5341`
3. Trigger Hangfire jobs and inspect events

Useful structured queries in Seq:

```text
JobName = 'HolidayBackfillJob' and @Level = 'Error'
```
Shows failed backfill executions.

```text
JobName = 'HolidayBackfillJob' and CountryCode = 'US' and (Year = 2026 or SliceStartYear = 2026)
```
Filters events for a specific country/year or slice.

```text
JobName = 'HolidayBackfillJob' and SliceDurationMs > 5000
```
Highlights slow slices (over 5 seconds).

```text
JobName = 'HolidayBackfillJob' and SliceStartYear >= 1980 and SliceEndYear <= 2027
```
Tracks slice execution coverage during backfill.

Logged properties for analysis include:
- `JobName`
- `CountryCode`
- `Year`
- `SliceStartYear`
- `SliceEndYear`
- `SliceDurationMs`

---



---

## 📞 API Rate Limiting

The Nager.Date API has rate limits. The built-in Polly circuit breaker handles rate-limit responses:

- If API returns 429, requests are retried with backoff
- After 3 failures, circuit breaker opens for 30 seconds
- Idempotent ingestion ensures data isn't lost

---

## 📚 Additional Resources

- [Nager.Date API Documentation](https://date.nager.at/scalar/)
- [Entity Framework Core Documentation](https://learn.microsoft.com/ef/core/)
- [Hangfire Documentation](https://docs.hangfire.io/)
- [Polly Resilience Policies](https://github.com/App-vNext/Polly)
- [ASP.NET Core Documentation](https://learn.microsoft.com/aspnet/core/)

---

## ✨ Key Features Summary

✅ **Production-Ready Architecture**: Clean, layered design with SOLID principles  
✅ **REST API**: Three comprehensive endpoints for holiday queries  
✅ **Razor Pages UI**: Beautiful Tailwind CSS dashboard  
✅ **Background Jobs**: Automated monthly data ingestion via Hangfire  
✅ **Performance**: Composite clustering index, memory caching, pre-calculated fields  
✅ **Resilience**: Polly retry policies, circuit breakers, global exception handling  
✅ **Testing**: 34 comprehensive unit and integration tests  
✅ **Documentation**: Complete API docs (Swagger) and this README  

---

**Last Updated**: June 28, 2026  
**Developed By**: Mateus Mascarenhas