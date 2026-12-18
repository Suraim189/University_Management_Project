using CampusConnect.Utilities;
using Xunit;

namespace CampusConnect.Tests;

public sealed class CsvTextTests
{
    [Fact]
    public void Escape_PlainText_IsUnchanged()
    {
        Assert.Equal("hello world", CsvText.Escape("hello world"));
        Assert.Equal(string.Empty, CsvText.Escape(string.Empty));
        Assert.Equal(string.Empty, CsvText.Escape(null));
    }

    [Fact]
    public void Escape_Comma_WrapsFieldInQuotes()
    {
        Assert.Equal("\"Fan not working, room 204\"", CsvText.Escape("Fan not working, room 204"));
    }

    [Fact]
    public void Escape_Quote_DoublesTheQuoteAndWrapsField()
    {
        Assert.Equal("\"say \"\"hello\"\"\"", CsvText.Escape("say \"hello\""));
    }

    [Fact]
    public void Escape_LineBreak_WrapsFieldInQuotes()
    {
        Assert.Equal("\"line one\nline two\"", CsvText.Escape("line one\nline two"));
        Assert.Equal("\"line one\r\nline two\"", CsvText.Escape("line one\r\nline two"));
    }

    [Fact]
    public void FormatRow_JoinsEscapedFieldsWithCommas()
    {
        string row = CsvText.FormatRow(new[] { "a", "b,c", "d" });

        Assert.Equal("a,\"b,c\",d", row);
    }

    [Fact]
    public void FormatRow_KeepsEmptyFields()
    {
        Assert.Equal("a,,c", CsvText.FormatRow(new[] { "a", string.Empty, "c" }));
    }

    [Fact]
    public void Parse_HandlesQuotedCommaAndEmptyFields()
    {
        string[][] rows = CsvText.Parse("a,\"b,c\",,d\r\n1,2,3,4\r\n");

        Assert.Equal(2, rows.Length);
        Assert.Equal(new[] { "a", "b,c", string.Empty, "d" }, rows[0]);
        Assert.Equal(new[] { "1", "2", "3", "4" }, rows[1]);
    }

    [Fact]
    public void Parse_HandlesDoubledQuotesInsideQuotedField()
    {
        string[][] rows = CsvText.Parse("\"say \"\"hello\"\"\",plain\r\n");

        Assert.Single(rows);
        Assert.Equal("say \"hello\"", rows[0][0]);
        Assert.Equal("plain", rows[0][1]);
    }

    [Fact]
    public void Parse_HandlesLineBreakInsideQuotedField()
    {
        string[][] rows = CsvText.Parse("\"line one\nline two\",next\r\n");

        Assert.Single(rows);
        Assert.Equal("line one\nline two", rows[0][0]);
        Assert.Equal("next", rows[0][1]);
    }

    [Fact]
    public void FormatAndParse_RoundTripsTrickyFields()
    {
        string[] fields =
        {
            "plain",
            "with,comma",
            "with \"quotes\"",
            "line one\nline two",
            string.Empty,
            "tab\there"
        };

        string text = CsvText.FormatRow(fields) + "\r\n";
        string[][] rows = CsvText.Parse(text);

        Assert.Single(rows);
        Assert.Equal(fields, rows[0]);
    }

    [Fact]
    public void FormatFile_WritesHeaderThenRows()
    {
        string text = CsvText.FormatFile(
            new[] { "Id", "Name" },
            new[]
            {
                new[] { "1", "A, B" },
                new[] { "2", "C" }
            });

        Assert.Equal("Id,Name\r\n1,\"A, B\"\r\n2,C\r\n", text);
    }

    [Fact]
    public void Parse_EmptyAndBlankContent_ReturnsNoRows()
    {
        Assert.Empty(CsvText.Parse(null));
        Assert.Empty(CsvText.Parse(string.Empty));
        Assert.Empty(CsvText.Parse("\r\n\r\n"));
    }

    [Fact]
    public void Parse_StripsByteOrderMark()
    {
        string[][] rows = CsvText.Parse("\uFEFFA,B\r\n1,2\r\n");

        Assert.Equal(2, rows.Length);
        Assert.Equal(new[] { "A", "B" }, rows[0]);
    }

    [Fact]
    public void Parse_LastRowWithoutLineBreak_IsIncluded()
    {
        string[][] rows = CsvText.Parse("A,B\r\n1,2");

        Assert.Equal(2, rows.Length);
        Assert.Equal(new[] { "1", "2" }, rows[1]);
    }

    [Fact]
    public void Parse_UnclosedQuote_ThrowsFormatException()
    {
        Assert.Throws<FormatException>(() => CsvText.Parse("\"never closed"));
    }
}
