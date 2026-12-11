using CampusConnect.Models;
using CampusConnect.Utilities;
using Xunit;

namespace CampusConnect.Tests;

public sealed class ValidationHelperTests
{
    [Fact]
    public void RequireText_ReturnsTrimmedValue()
    {
        string result = ValidationHelper.RequireText("  Main Hall  ", "Name");

        Assert.Equal("Main Hall", result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void RequireText_RejectsMissingValue(string? value)
    {
        ValidationException exception = Assert.Throws<ValidationException>(
            () => ValidationHelper.RequireText(value, "Name"));

        Assert.Equal("Name", exception.FieldName);
    }

    [Fact]
    public void RequireText_RejectsTooShortAndTooLongValues()
    {
        Assert.Throws<ValidationException>(
            () => ValidationHelper.RequireText("AB", "Name", minLength: 3));
        Assert.Throws<ValidationException>(
            () => ValidationHelper.RequireText("ABCDEF", "Name", maxLength: 5));
    }

    [Theory]
    [InlineData("student@example.edu")]
    [InlineData("first.last@campus.edu.pk")]
    public void RequireEmail_AcceptsValidAddresses(string email)
    {
        Assert.Equal(email, ValidationHelper.RequireEmail(email, "Email"));
        Assert.True(ValidationHelper.IsValidEmail(email));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-an-email")]
    [InlineData("missing@domain")]
    [InlineData("two..dots@example.edu")]
    [InlineData("space in@example.edu")]
    public void RequireEmail_RejectsInvalidAddresses(string? email)
    {
        Assert.Throws<ValidationException>(
            () => ValidationHelper.RequireEmail(email, "Email"));
        Assert.False(ValidationHelper.IsValidEmail(email));
    }

    [Fact]
    public void RequirePositive_RejectsZeroAndNegativeCapacity()
    {
        ValidationHelper.RequirePositive(1, "Capacity");

        Assert.Throws<ValidationException>(
            () => ValidationHelper.RequirePositive(0, "Capacity"));
        Assert.Throws<ValidationException>(
            () => ValidationHelper.RequirePositive(-5, "Capacity"));
    }

    [Fact]
    public void RequireNonNegative_AllowsZeroButRejectsNegativeDistance()
    {
        ValidationHelper.RequireNonNegative(0d, "Distance");

        Assert.Throws<ValidationException>(
            () => ValidationHelper.RequireNonNegative(-0.01d, "Distance"));
    }

    [Fact]
    public void RequireDateRange_RequiresStartBeforeEnd()
    {
        DateTime start = new(2026, 4, 10, 9, 0, 0, DateTimeKind.Utc);

        ValidationHelper.RequireDateRange(start, start.AddHours(2), "Reservation");

        Assert.Throws<ValidationException>(
            () => ValidationHelper.RequireDateRange(start, start, "Reservation"));
        Assert.Throws<ValidationException>(
            () => ValidationHelper.RequireDateRange(start, start.AddMinutes(-1), "Reservation"));
    }

    [Fact]
    public void RequireRange_EnforcesInclusiveBounds()
    {
        ValidationHelper.RequireRange(1, 1, 12, "Semester");
        ValidationHelper.RequireRange(12, 1, 12, "Semester");

        Assert.Throws<ValidationException>(
            () => ValidationHelper.RequireRange(0, 1, 12, "Semester"));
        Assert.Throws<ValidationException>(
            () => ValidationHelper.RequireRange(13, 1, 12, "Semester"));
    }

    [Fact]
    public void RequirePasswordHash_AcceptsValidPbkdf2Format()
    {
        string salt = Convert.ToBase64String(new byte[16]);
        string hash = Convert.ToBase64String(new byte[32]);
        string value = $"100000.{salt}.{hash}";

        ValidationHelper.RequirePasswordHash(value, "PasswordHash");

        Assert.True(ValidationHelper.IsValidPasswordHash(value));
    }

    [Theory]
    [InlineData("")]
    [InlineData("plain-text")]
    [InlineData("99999.AAAAAAAAAAAAAAAAAAAAAA==.AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=")]
    [InlineData("100000.not-base64.also-not-base64")]
    [InlineData("100000.AAAAAAAAAAAAAAAAAAAAAA==")]
    public void RequirePasswordHash_RejectsMalformedValues(string value)
    {
        Assert.Throws<ValidationException>(
            () => ValidationHelper.RequirePasswordHash(value, "PasswordHash"));
        Assert.False(ValidationHelper.IsValidPasswordHash(value));
    }

    [Fact]
    public void RequireEnum_RejectsUndefinedValues()
    {
        ValidationHelper.RequireEnum(Priority.High, "Priority");

        Assert.Throws<ValidationException>(
            () => ValidationHelper.RequireEnum((Priority)99, "Priority"));
    }

    [Fact]
    public void ValidateOptionalPhone_AllowsEmptyAndRejectsInvalidCharacters()
    {
        Assert.Null(ValidationHelper.ValidateOptionalPhone("   ", "Phone"));
        Assert.Equal("+92 300-1234567", ValidationHelper.ValidateOptionalPhone(" +92 300-1234567 ", "Phone"));

        Assert.Throws<ValidationException>(
            () => ValidationHelper.ValidateOptionalPhone("call-me", "Phone"));
    }
}
