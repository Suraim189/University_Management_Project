using System.IO;
using CampusConnect.DataAccess;
using CampusConnect.Utilities;
using Xunit;

namespace CampusConnect.Tests;

public sealed class FileManagerTests
{
    [Fact]
    public void WriteAndRead_RoundTripsText()
    {
        string folder = CreateTempFolder();

        try
        {
            string filePath = Path.Combine(folder, "sample.txt");

            FileManager.WriteAllTextAtomic(filePath, "first line\r\nsecond line\r\n");

            Assert.Equal("first line\r\nsecond line\r\n", FileManager.ReadAllText(filePath));
            Assert.False(File.Exists(filePath + ".tmp"));
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void SecondWrite_KeepsPreviousVersionInBackup()
    {
        string folder = CreateTempFolder();

        try
        {
            string filePath = Path.Combine(folder, "sample.txt");

            FileManager.WriteAllTextAtomic(filePath, "version one");
            FileManager.WriteAllTextAtomic(filePath, "version two");

            Assert.Equal("version two", FileManager.ReadAllText(filePath));
            Assert.Equal("version one", FileManager.ReadAllText(filePath + ".bak"));
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void Write_CreatesMissingFolder()
    {
        string folder = Path.Combine(CreateTempFolder(), "nested", "data");

        try
        {
            string filePath = Path.Combine(folder, "sample.txt");

            FileManager.WriteAllTextAtomic(filePath, "hello");

            Assert.True(File.Exists(filePath));
        }
        finally
        {
            DeleteTempFolder(Path.GetDirectoryName(Path.GetDirectoryName(folder))!);
        }
    }

    [Fact]
    public void ReadAllText_MissingFile_ReturnsEmptyText()
    {
        string folder = CreateTempFolder();

        try
        {
            string filePath = Path.Combine(folder, "missing.txt");

            Assert.Equal(string.Empty, FileManager.ReadAllText(filePath));
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void Write_DoesNotAddByteOrderMark()
    {
        string folder = CreateTempFolder();

        try
        {
            string filePath = Path.Combine(folder, "sample.txt");

            FileManager.WriteAllTextAtomic(filePath, "A,B");

            byte[] bytes = File.ReadAllBytes(filePath);

            Assert.True(bytes.Length > 0);
            Assert.Equal((byte)'A', bytes[0]);
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void EnsureFile_CreatesHeaderOnlyFile()
    {
        string folder = CreateTempFolder();

        try
        {
            string filePath = Path.Combine(folder, "items.txt");

            FileManager.EnsureFile(filePath, new[] { "Id", "Name" });

            Assert.Equal("Id,Name\r\n", FileManager.ReadAllText(filePath));
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void EnsureFile_DoesNotOverwriteExistingFile()
    {
        string folder = CreateTempFolder();

        try
        {
            string filePath = Path.Combine(folder, "items.txt");

            FileManager.WriteAllTextAtomic(filePath, "old content");
            FileManager.EnsureFile(filePath, new[] { "Id", "Name" });

            Assert.Equal("old content", FileManager.ReadAllText(filePath));
        }
        finally
        {
            DeleteTempFolder(folder);
        }
    }

    [Fact]
    public void Write_EmptyPath_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => FileManager.WriteAllTextAtomic(" ", "text"));
    }

    private static string CreateTempFolder()
    {
        string folder = Path.Combine(
            Path.GetTempPath(),
            "CampusConnectTests",
            Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(folder);
        return folder;
    }

    private static void DeleteTempFolder(string folder)
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
