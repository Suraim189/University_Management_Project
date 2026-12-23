using CampusConnect.Utilities;
using Xunit;

namespace CampusConnect.Tests;

public sealed class IdGeneratorTests
{
    [Fact]
    public void NextId_EmptyIds_StartsAt0001()
    {
        Assert.Equal("ACT-0001", IdGenerator.NextId("ACT", Array.Empty<string>()));
    }

    [Fact]
    public void NextId_UnsortedIds_UsesHighestNumberPlusOne()
    {
        string[] existingIds = { "ACT-0003", "ACT-0001", "ACT-0012" };

        Assert.Equal("ACT-0013", IdGenerator.NextId("ACT", existingIds));
    }

    [Fact]
    public void NextId_IgnoresOtherPrefixesAndMalformedIds()
    {
        string[] existingIds =
        {
            "STU-0099",
            "ACT-0005",
            "ACT-bad",
            "ACT-",
            "ACT-0002x"
        };

        Assert.Equal("ACT-0006", IdGenerator.NextId("ACT", existingIds));
    }

    [Fact]
    public void NextId_NullIds_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(
            () => IdGenerator.NextId("ACT", null!));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void NextId_BlankPrefix_ThrowsArgumentException(string prefix)
    {
        Assert.Throws<ArgumentException>(
            () => IdGenerator.NextId(prefix, Array.Empty<string>()));
    }
}
