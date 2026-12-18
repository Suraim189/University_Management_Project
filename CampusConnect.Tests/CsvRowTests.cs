using CampusConnect.DataAccess;
using CampusConnect.Models;
using Xunit;

namespace CampusConnect.Tests;

public sealed class CsvRowTests
{
    [Fact]
    public void Text_MissingColumn_ReturnsEmptyText()
    {
        string[] fields = { "only" };

        Assert.Equal("only", CsvRow.Text(fields, 0));
        Assert.Equal(string.Empty, CsvRow.Text(fields, 5));
        Assert.Equal(string.Empty, CsvRow.Text(fields, -1));
    }

    [Fact]
    public void OptionalText_EmptyValueBecomesNull()
    {
        string[] fields = { "value", string.Empty };

        Assert.Equal("value", CsvRow.OptionalText(fields, 0));
        Assert.Null(CsvRow.OptionalText(fields, 1));
    }

    [Fact]
    public void TryIntAndDouble_ParseInvariantNumbers()
    {
        string[] fields = { "42", "120.5", "abc" };

        Assert.True(CsvRow.TryInt(fields, 0, out int number));
        Assert.Equal(42, number);
        Assert.False(CsvRow.TryInt(fields, 2, out _));

        Assert.True(CsvRow.TryDouble(fields, 1, out double distance));
        Assert.Equal(120.5, distance);
        Assert.False(CsvRow.TryDouble(fields, 2, out _));
    }

    [Fact]
    public void TryBool_AcceptsTrueAndFalse()
    {
        string[] fields = { "true", "False", "yes" };

        Assert.True(CsvRow.TryBool(fields, 0, out bool first));
        Assert.True(first);
        Assert.True(CsvRow.TryBool(fields, 1, out bool second));
        Assert.False(second);
        Assert.False(CsvRow.TryBool(fields, 2, out _));
    }

    [Fact]
    public void TryDateTime_ReadsIso8601()
    {
        string[] fields = { "2026-12-20T09:30:00", "not a date" };

        Assert.True(CsvRow.TryDateTime(fields, 0, out DateTime value));
        Assert.Equal(new DateTime(2026, 12, 20, 9, 30, 0), value);
        Assert.False(CsvRow.TryDateTime(fields, 1, out _));
    }

    [Fact]
    public void TryEnum_ReadsNamesCaseInsensitively_AndRejectsNumbers()
    {
        string[] fields = { "high", "4", "Unknown" };

        Assert.True(CsvRow.TryEnum(fields, 0, out Priority priority));
        Assert.Equal(Priority.High, priority);
        Assert.False(CsvRow.TryEnum(fields, 1, out Priority _));
        Assert.False(CsvRow.TryEnum(fields, 2, out Priority _));
    }

    [Fact]
    public void FormatHelpers_ProduceInvariantText()
    {
        Assert.Equal("2026-12-20T09:30:00", CsvRow.FormatDateTime(new DateTime(2026, 12,20, 9, 30, 0)));
        Assert.Equal("120.5", CsvRow.FormatDouble(120.5));
        Assert.Equal("true", CsvRow.FormatBool(true));
        Assert.Equal("false", CsvRow.FormatBool(false));
        Assert.Equal("-7", CsvRow.FormatInt(-7));
    }
}
