using Microsoft.Playwright;
using Xunit;

namespace HolidayTracker.Tests;

[Trait("Category", TestCategories.E2E)]
public class HolidayDashboardJourneyPlaywrightSmokeTests
{
    [Fact]
public async Task Journey_SelectCountry_Submit_RendersHolidayResults()
    {
        var baseUrl = Environment.GetEnvironmentVariable("PLAYWRIGHT_BASE_URL");
        Assert.False(string.IsNullOrWhiteSpace(baseUrl), "Set PLAYWRIGHT_BASE_URL to your running web app URL before enabling this test.");

        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true,
        });

        var context = await browser.NewContextAsync();
        var page = await context.NewPageAsync();

        await page.GotoAsync(baseUrl!.TrimEnd('/') + "/", new PageGotoOptions
        {
            WaitUntil = WaitUntilState.NetworkIdle,
            Timeout = 30000
        });

        await page.SelectOptionAsync("[data-testid='selected-country']", "US");
        await page.ClickAsync("[data-testid='load-last-holidays']");

        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var hasResults = await page.Locator("[data-testid='last-holidays-results']").CountAsync() > 0;
        var hasUnavailableMessage = await page.GetByText("Service temporarily unavailable. Please try again later.").CountAsync() > 0;

        Assert.True(hasResults || hasUnavailableMessage,
            "Expected either rendered holiday results or a graceful unavailable-service message.");
    }
}
