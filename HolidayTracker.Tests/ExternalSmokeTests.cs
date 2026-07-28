using System.Net.Http.Headers;
using System.Text.Json;
using Xunit;

namespace HolidayTracker.Tests;

[Trait("Category", TestCategories.External)]
public class ExternalSmokeTests
{
    [Fact]
    public async Task NagerDateApi_PublicHolidays_Smoke_ContractSchema()
    {
        const string countryCode = "US";
        var year = DateTime.UtcNow.Year;
        var url = $"https://date.nager.at/api/v3/PublicHolidays/{year}/{countryCode}";

        using var httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(15)
        };

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
        var payload = await response.Content.ReadAsStringAsync();

        Assert.True(
            response.IsSuccessStatusCode,
            $"External smoke failed: expected success status but got {(int)response.StatusCode} ({response.StatusCode}) for {countryCode}/{year}. Body: {Trim(payload)}");
        Assert.False(
            string.IsNullOrWhiteSpace(payload),
            $"External smoke failed: empty response body for {countryCode}/{year}.");

        using var json = JsonDocument.Parse(payload);
        Assert.Equal(JsonValueKind.Array, json.RootElement.ValueKind);
        Assert.True(
            json.RootElement.GetArrayLength() > 0,
            $"External smoke failed: expected at least one holiday for {countryCode}/{year}, but received an empty array.");

        var first = json.RootElement[0];
        Assert.Equal(JsonValueKind.Object, first.ValueKind);

        Assert.True(first.TryGetProperty("date", out var dateElement), "External smoke failed: 'date' property is missing.");
        Assert.Equal(JsonValueKind.String, dateElement.ValueKind);
        var dateText = dateElement.GetString();
        Assert.True(
            DateOnly.TryParse(dateText, out _),
            $"External smoke failed: 'date' value '{dateText}' is not a valid date string.");

        Assert.True(first.TryGetProperty("localName", out var localNameElement), "External smoke failed: 'localName' property is missing.");
        Assert.Equal(JsonValueKind.String, localNameElement.ValueKind);
        Assert.False(string.IsNullOrWhiteSpace(localNameElement.GetString()), "External smoke failed: 'localName' is empty.");

        Assert.True(first.TryGetProperty("name", out var nameElement), "External smoke failed: 'name' property is missing.");
        Assert.Equal(JsonValueKind.String, nameElement.ValueKind);
        Assert.False(string.IsNullOrWhiteSpace(nameElement.GetString()), "External smoke failed: 'name' is empty.");

        Assert.True(first.TryGetProperty("types", out var typesElement), "External smoke failed: 'types' property is missing.");
        Assert.Equal(JsonValueKind.Array, typesElement.ValueKind);
        Assert.True(typesElement.GetArrayLength() > 0, "External smoke failed: 'types' array is empty.");

        foreach (var typeElement in typesElement.EnumerateArray())
        {
            Assert.Equal(JsonValueKind.String, typeElement.ValueKind);
            Assert.False(string.IsNullOrWhiteSpace(typeElement.GetString()), "External smoke failed: 'types' contains an empty value.");
        }
    }

    private static string Trim(string value)
    {
        const int maxLength = 300;
        if (string.IsNullOrEmpty(value) || value.Length <= maxLength)
        {
            return value;
        }

        return value[..maxLength] + "...";
    }
}