using System.Security.Cryptography;

namespace UrbanAdmin.Tenant.Mobile.Tests;

/// <summary>
/// 047-snyk-security-scans (T011): user names and passwords made when the test runs, for the test values the first code
/// scan reported (Snyk Code, "Use of Hardcoded Credentials"); use it for new test credentials too.
/// </summary>
internal static class TestValues
{
    /// <summary>
    /// <paramref name="label"/>, a dash and 12 random letters from g to p. No digit and none of the letters the search
    /// tests type ("beat", "101", "zzz"), so a search, a filter or the sort order sees only the label.
    /// </summary>
    public static string Name(string label) =>
        $"{label}-{string.Concat(RandomNumberGenerator.GetBytes(12).Select(b => (char)('g' + b % 10)))}";

    /// <summary>A random secret, as hex.</summary>
    public static string Secret() => Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
}
