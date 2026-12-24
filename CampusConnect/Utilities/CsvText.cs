using System.Text;
using CampusConnect.DataStructures;

namespace CampusConnect.Utilities;

/// <summary>
/// Hand-written RFC 4180 comma-separated text helpers used by the <c>.txt</c>
/// data files.
///
/// A field must be wrapped in double quotes when it contains a comma,
/// a double quote, or a line break. A double quote inside a quoted field is
/// written twice ("").
///
/// This class only converts between text and rows of strings. It does not
/// know about CampusConnect models, so it can be tested on its own.
/// </summary>
public static class CsvText
{
    /// <summary>
    /// Escapes one field for comma-separated text output.
    /// Plain text is returned unchanged; special text is wrapped in quotes.
    /// </summary>
    public static string Escape(string? value)
    {
        string text = value ?? string.Empty;

        bool needsQuotes = false;

        for (int i = 0; i < text.Length; i++)
        {
            char current = text[i];

            if (current == ',' || current == '"' || current == '\r' || current == '\n')
            {
                needsQuotes = true;
                break;
            }
        }

        if (!needsQuotes)
        {
            return text;
        }

        // Double every embedded quote, then wrap the whole field in quotes.
        string escaped = text.Replace("\"", "\"\"");
        return "\"" + escaped + "\"";
    }

    /// <summary>Joins one row of fields into a single comma-separated line (without the line break).</summary>
    public static string FormatRow(string[] fields)
    {
        ArgumentNullException.ThrowIfNull(fields);

        StringBuilder builder = new StringBuilder();

        for (int i = 0; i < fields.Length; i++)
        {
            if (i > 0)
            {
                builder.Append(',');
            }

            builder.Append(Escape(fields[i]));
        }

        return builder.ToString();
    }

    /// <summary>
    /// Builds a complete comma-separated text document: a header row followed by data rows.
    /// Every line ends with CRLF, which is the RFC 4180 convention.
    /// </summary>
    public static string FormatFile(string[] header, string[][] rows)
    {
        ArgumentNullException.ThrowIfNull(header);
        ArgumentNullException.ThrowIfNull(rows);

        StringBuilder builder = new StringBuilder();
        builder.Append(FormatRow(header));
        builder.Append("\r\n");

        for (int i = 0; i < rows.Length; i++)
        {
            builder.Append(FormatRow(rows[i]));
            builder.Append("\r\n");
        }

        return builder.ToString();
    }

    /// <summary>
    /// Parses comma-separated text into rows of fields.
    ///
    /// This parser reads the text one character at a time, so a comma or line
    /// break inside a quoted field does not split the row.
    /// An empty document returns an empty array.
    /// </summary>
    public static string[][] Parse(string? content)
    {
        if (string.IsNullOrEmpty(content))
        {
            return Array.Empty<string[]>();
        }

        // A byte-order mark can appear at the start of a UTF-8 file.
        if (content[0] == '\uFEFF')
        {
            content = content.Substring(1);
        }

        CustomLinkedList<string[]> rows = new CustomLinkedList<string[]>();
        CustomLinkedList<string> fields = new CustomLinkedList<string>();
        StringBuilder field = new StringBuilder();

        bool insideQuotes = false;
        bool rowHasContent = false;

        for (int i = 0; i < content.Length; i++)
        {
            char current = content[i];

            if (insideQuotes)
            {
                if (current == '"')
                {
                    // Two quotes inside a quoted field mean one real quote.
                    if (i + 1 < content.Length && content[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else
                    {
                        insideQuotes = false;
                    }
                }
                else
                {
                    field.Append(current);
                }

                rowHasContent = true;
                continue;
            }

            if (current == '"')
            {
                insideQuotes = true;
                rowHasContent = true;
                continue;
            }

            if (current == ',')
            {
                fields.AddLast(field.ToString());
                field.Clear();
                rowHasContent = true;
                continue;
            }

            if (current == '\r' || current == '\n')
            {
                // Treat CRLF as one line break.
                if (current == '\r' && i + 1 < content.Length && content[i + 1] == '\n')
                {
                    i++;
                }

                if (rowHasContent || field.Length > 0 || fields.Count > 0)
                {
                    fields.AddLast(field.ToString());
                    rows.AddLast(fields.ToArray());
                    fields.Clear();
                    field.Clear();
                    rowHasContent = false;
                }

                continue;
            }

            field.Append(current);
            rowHasContent = true;
        }

        if (insideQuotes)
        {
            throw new FormatException("The comma-separated text ends inside a quoted field.");
        }

        // The last row may not have a line break after it.
        if (rowHasContent || field.Length > 0 || fields.Count > 0)
        {
            fields.AddLast(field.ToString());
            rows.AddLast(fields.ToArray());
        }

        return rows.ToArray();
    }
}
