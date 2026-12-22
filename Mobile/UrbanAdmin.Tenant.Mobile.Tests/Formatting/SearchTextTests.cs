using UrbanAdmin.Tenant.Mobile.Core.Formatting;

namespace UrbanAdmin.Tenant.Mobile.Tests.Formatting;

// 034-ui-flow-polish US3 (FR-021): search ignores case, accents and surrounding spaces.
public class SearchTextTests
{
    [Theory]
    [InlineData("Gómez", "gom")]
    [InlineData("GOMEZ", "gom")]
    [InlineData("Laura Gómez", "  GÓMEZ ")]
    public void Matches_IgnoringCaseAccentsAndSpaces(string haystack, string needle) =>
        Assert.True(SearchText.Matches(haystack, needle));

    [Theory]
    [InlineData("Gómez", "")]
    [InlineData("Gómez", "   ")]
    [InlineData(null, "  ")]
    public void ABlankSearch_MatchesEverything(string? haystack, string needle) =>
        Assert.True(SearchText.Matches(haystack, needle));

    [Fact]
    public void ANullOrDifferentHaystack_DoesNotMatchANonEmptySearch()
    {
        Assert.False(SearchText.Matches(null, "gom"));
        Assert.False(SearchText.Matches("Pérez", "gom"));
    }
}
