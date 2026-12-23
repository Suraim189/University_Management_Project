using CampusConnect.Utilities;
using Xunit;

namespace CampusConnect.Tests;

public sealed class UsernameNormalizerTests
{
    [Theory]
    [InlineData("admin", "admin")]
    [InlineData("  Admin  ", "admin")]
    [InlineData("FACULTY1", "faculty1")]
    public void Normalize_TrimsAndLowercases(string input, string expected)
    {
        Assert.Equal(expected, UsernameNormalizer.Normalize(input));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Normalize_NullOrBlank_ReturnsEmpty(string? input)
    {
        Assert.Equal(string.Empty, UsernameNormalizer.Normalize(input));
    }
}
