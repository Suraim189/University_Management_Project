using System.Text;
using CampusConnect.Utilities;

namespace CampusConnect.DataAccess;

/// <summary>
/// Reads and writes text files safely.
///
/// A normal File.WriteAllText would erase the old file first. If the program
/// crashed during that write, the old data would be lost. Instead we:
///   1. write the new text to "file.tmp",
///   2. flush it to disk,
///   3. replace the real file with the temporary file,
///   4. keep the previous version as "file.bak".
/// </summary>
public static class FileManager
{
    private static readonly UTF8Encoding Utf8WithoutBom = new UTF8Encoding(false);

    /// <summary>Creates the folder when it does not exist.</summary>
    public static void EnsureDirectory(string folderPath)
    {
        if (string.IsNullOrWhiteSpace(folderPath))
        {
            throw new ArgumentException("A folder path is required.", nameof(folderPath));
        }

        try
        {
            Directory.CreateDirectory(folderPath);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new StorageException(
                "Could not create the data folder '" + folderPath + "'. " + exception.Message,
                exception);
        }
    }

    /// <summary>Returns the file text, or an empty string when the file does not exist.</summary>
    public static string ReadAllText(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("A file path is required.", nameof(filePath));
        }

        if (!File.Exists(filePath))
        {
            return string.Empty;
        }

        try
        {
            return File.ReadAllText(filePath);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new StorageException(
                "Could not read the file '" + filePath + "'. " + exception.Message,
                exception);
        }
    }

    /// <summary>
    /// Writes text using the temporary-file + replace pattern described above.
    /// The backup is best effort; a missing backup never hides a write error.
    /// </summary>
    public static void WriteAllTextAtomic(string filePath, string content)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("A file path is required.", nameof(filePath));
        }

        string folderPath = Path.GetDirectoryName(filePath) ?? ".";
        EnsureDirectory(folderPath);

        string temporaryPath = filePath + ".tmp";
        string backupPath = filePath + ".bak";

        try
        {
            byte[] bytes = Utf8WithoutBom.GetBytes(content);

            using (FileStream stream = new FileStream(
                temporaryPath,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(flushToDisk: true);
            }

            if (File.Exists(filePath))
            {
                // File.Replace swaps the files and copies the old one to .bak.
                File.Replace(temporaryPath, filePath, backupPath, ignoreMetadataErrors: true);
            }
            else
            {
                File.Move(temporaryPath, filePath);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            TryDelete(temporaryPath);

            throw new StorageException(
                "Could not save the file '" + filePath + "'. " + exception.Message,
                exception);
        }
    }

    /// <summary>
    /// Creates a comma-separated text file with only its header row when the file is missing.
    /// Existing files are never changed.
    /// </summary>
    public static void EnsureFile(string filePath, string[] header)
    {
        if (File.Exists(filePath))
        {
            return;
        }

        string text = CsvText.FormatFile(header, Array.Empty<string[]>());
        WriteAllTextAtomic(filePath, text);
    }

    private static void TryDelete(string filePath)
    {
        try
        {
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // A leftover .tmp file is harmless. The real save error is more useful.
            _ = exception;
        }
    }
}
