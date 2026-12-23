using CampusConnect.Utilities;
using Xunit;

namespace CampusConnect.Tests;

public sealed class PasswordHasherTests
{
    [Fact]
    public void HashPassword_ReturnsValidPbkdf2Format()
    {
        string storedHash = PasswordHasher.HashPassword("Admin@123");

        string[] parts = storedHash.Split('.');

        Assert.Equal(3, parts.Length);
        Assert.Equal("100000", parts[0]);
        Assert.True(ValidationHelper.IsValidPasswordHash(storedHash));
        Assert.Equal(16, Convert.FromBase64String(parts[1]).Length);
        Assert.Equal(32, Convert.FromBase64String(parts[2]).Length);
    }

    [Fact]
    public void HashPassword_SamePasswordTwice_UsesDifferentSalt()
    {
        string firstHash = PasswordHasher.HashPassword("Admin@123");
        string secondHash = PasswordHasher.HashPassword("Admin@123");

        Assert.NotEqual(firstHash, secondHash);
        Assert.True(PasswordHasher.VerifyPassword("Admin@123", firstHash));
        Assert.True(PasswordHasher.VerifyPassword("Admin@123", secondHash));
    }

    [Fact]
    public void VerifyPassword_CorrectPassword_ReturnsTrue()
    {
        string storedHash = PasswordHasher.HashPassword("Student@123");

        Assert.True(PasswordHasher.VerifyPassword("Student@123", storedHash));
    }

    [Fact]
    public void VerifyPassword_WrongPassword_ReturnsFalse()
    {
        string storedHash = PasswordHasher.HashPassword("Student@123");

        Assert.False(PasswordHasher.VerifyPassword("Student@124", storedHash));
        Assert.False(PasswordHasher.VerifyPassword("student@123", storedHash));
    }

    [Fact]
    public void VerifyPassword_NullOrEmptyPassword_ReturnsFalse()
    {
        string storedHash = PasswordHasher.HashPassword("Admin@123");

        Assert.False(PasswordHasher.VerifyPassword(null, storedHash));
        Assert.False(PasswordHasher.VerifyPassword(string.Empty, storedHash));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-hash")]
    [InlineData("100000.onlytwo")]
    [InlineData("99999.c2FsdA==.aGFzaA==")]
    [InlineData("100000.%%%.aGFzaA==")]
    [InlineData("100000.c2FsdA==.aGFzaA==")]
    public void VerifyPassword_MalformedStoredHash_ReturnsFalse(string? storedHash)
    {
        Assert.False(PasswordHasher.VerifyPassword("Admin@123", storedHash));
    }

    [Fact]
    public void HashPassword_NullPassword_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(
            () => PasswordHasher.HashPassword(null!));
    }

    [Fact]
    public void HashPassword_EmptyPassword_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(
            () => PasswordHasher.HashPassword(string.Empty));
    }

    [Fact]
    public void HashPassword_BelowMinimumIterations_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => PasswordHasher.HashPassword("Admin@123", iterations: 99_999));
    }
}
