using HolidayTracker.Core.Extensions;
using Xunit;

namespace HolidayTracker.Tests;

public class HolidayTypeExtensionsTests
{
    [Fact]
    public void ContainsPublicHolidayType_ReturnsTrue_WhenPublicTypeExists_CaseInsensitive()
    {
        var types = new[] { "Bank", "public", "School" };

        var result = types.ContainsPublicHolidayType();

        Assert.True(result);
    }

    [Fact]
    public void ContainsPublicHolidayType_ReturnsTrue_WhenPublicTypeHasWhitespace()
    {
        var types = new[] { "  Public  " };

        var result = types.ContainsPublicHolidayType();

        Assert.True(result);
    }

    [Fact]
    public void ContainsPublicHolidayType_ReturnsFalse_WhenPublicTypeMissing()
    {
        var types = new[] { "Bank", "Observance" };

        var result = types.ContainsPublicHolidayType();

        Assert.False(result);
    }

    [Fact]
    public void ContainsPublicHolidayType_ReturnsFalse_WhenInputIsNull()
    {
        IEnumerable<string>? types = null;

        var result = types.ContainsPublicHolidayType();

        Assert.False(result);
    }
}
