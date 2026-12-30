using System;
using System.IO;
using System.Linq;
using GTFO_GUIEditor.Services;
using Xunit;

namespace GTFO_GUIEditor.Tests;

public class SafeFileTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), $"SafeFile_Test_{Guid.NewGuid():N}");

    public SafeFileTests()
    {
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, true);
        }
    }

    [Fact]
    public void WriteAllText_CreatesMissingDirectoryAndWritesUtf8WithoutBom()
    {
        string path = Path.Combine(_tempDir, "nested", "out.json");

        SafeFile.WriteAllText(path, "{\"name\":\"é\"}");

        byte[] bytes = File.ReadAllBytes(path);
        Assert.False(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF);
        Assert.Equal("{\"name\":\"é\"}", File.ReadAllText(path));
    }

    [Fact]
    public void WriteAllText_ReplacesExistingFileAndLeavesNoTempFiles()
    {
        string path = Path.Combine(_tempDir, "out.json");
        File.WriteAllText(path, "old content that is longer than the new content");

        SafeFile.WriteAllText(path, "new");

        Assert.Equal("new", File.ReadAllText(path));
        Assert.Equal(new[] { "out.json" }, Directory.GetFiles(_tempDir).Select(Path.GetFileName));
    }

    [Fact]
    public void WriteAllText_KeepBackup_PreservesPreviousVersion()
    {
        string path = Path.Combine(_tempDir, "project.rundown");
        SafeFile.WriteAllText(path, "v1", keepBackup: true);
        Assert.False(File.Exists(path + SafeFile.BackupExtension));

        SafeFile.WriteAllText(path, "v2", keepBackup: true);

        Assert.Equal("v2", File.ReadAllText(path));
        Assert.Equal("v1", File.ReadAllText(path + SafeFile.BackupExtension));
    }

    [Fact]
    public void WriteAllText_WhenTargetIsLocked_KeepsOriginalAndCleansUpTempFile()
    {
        string path = Path.Combine(_tempDir, "locked.json");
        File.WriteAllText(path, "original");

        using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            // Windows reports a locked replace target as either a sharing violation or access denied.
            var ex = Record.Exception(() => SafeFile.WriteAllText(path, "replacement"));
            Assert.True(ex is IOException or UnauthorizedAccessException, $"Unexpected exception: {ex}");
        }

        Assert.Equal("original", File.ReadAllText(path));
        Assert.Equal(new[] { "locked.json" }, Directory.GetFiles(_tempDir).Select(Path.GetFileName));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void WriteAllText_RejectsEmptyPath(string path)
    {
        Assert.Throws<ArgumentException>(() => SafeFile.WriteAllText(path, "x"));
    }
}
