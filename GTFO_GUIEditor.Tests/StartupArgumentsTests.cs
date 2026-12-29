using System;
using System.IO;
using GTFO_GUIEditor.Services;
using Xunit;

namespace GTFO_GUIEditor.Tests;

public sealed class StartupArgumentsTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"StartupArguments_{Guid.NewGuid():N}");

    public StartupArgumentsTests()
    {
        Directory.CreateDirectory(_directory);
    }

    [Fact]
    public void SelectsFirstExistingRundownFileAndIgnoresOptions()
    {
        string firstFile = Path.Combine(_directory, "first.rundown");
        string secondFile = Path.Combine(_directory, "second.RUNDOWN");
        File.WriteAllText(firstFile, "{}");
        File.WriteAllText(secondFile, "{}");

        string? selected = StartupArguments.SelectRundownFile(new[] { "--some-option", "missing.rundown", firstFile, secondFile });

        Assert.Equal(firstFile, selected);
    }

    [Fact]
    public void IgnoresNonRundownAndMissingPaths()
    {
        string otherFile = Path.Combine(_directory, "project.json");
        File.WriteAllText(otherFile, "{}");

        string? selected = StartupArguments.SelectRundownFile(new[]
        {
            "--verbose",
            otherFile,
            Path.Combine(_directory, "missing.rundown")
        });

        Assert.Null(selected);
    }

    [Fact]
    public void NullArgumentsReturnNull()
    {
        Assert.Null(StartupArguments.SelectRundownFile(null));
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }
}