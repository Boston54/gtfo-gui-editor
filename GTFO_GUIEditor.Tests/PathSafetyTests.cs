using System.IO;
using GTFO_GUIEditor.Models;
using GTFO_GUIEditor.Services;
using Xunit;

namespace GTFO_GUIEditor.Tests;

public class PathSafetyTests
{
    [Theory]
    [InlineData("R1A1", "R1A1")]
    [InlineData("  Deep Complex  ", "Deep Complex")]
    [InlineData("..\\..\\Windows\\evil", ".._.._Windows_evil")]
    [InlineData("a/b:c", "a_b_c")]
    [InlineData("Name...", "Name")]
    public void SanitizeFileNameComponent_ProducesSingleSafeComponent(string input, string expected)
    {
        string? result = PathSafety.SanitizeFileNameComponent(input);

        Assert.Equal(expected, result);
        Assert.True(PathSafety.IsSafeFileNameComponent(result));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("..")]
    [InlineData("///")]
    [InlineData("CON")]
    [InlineData("nul")]
    [InlineData("COM1.txt")]
    public void SanitizeFileNameComponent_ReturnsNullForUnusableNames(string? input)
    {
        Assert.Null(PathSafety.SanitizeFileNameComponent(input));
    }

    [Fact]
    public void SanitizeFileNameComponent_TruncatesLongNames()
    {
        string result = PathSafety.SanitizeFileNameComponent(new string('x', 500))!;

        Assert.Equal(PathSafety.DefaultMaxFileNameLength, result.Length);
    }

    [Theory]
    [InlineData("LevelA", true)]
    [InlineData("Level A_01", true)]
    [InlineData("..", false)]
    [InlineData("..\\secret", false)]
    [InlineData("sub/file", false)]
    [InlineData("C:\\abs", false)]
    [InlineData("trailing.", false)]
    [InlineData("AUX", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsSafeFileNameComponent_DetectsPathLikeNames(string? input, bool expected)
    {
        Assert.Equal(expected, PathSafety.IsSafeFileNameComponent(input));
    }

    [Fact]
    public void IsPathInsideDirectory_RejectsTraversalAndSiblingPrefixes()
    {
        string root = Path.Combine(Path.GetTempPath(), "PathSafetyRoot");

        Assert.True(PathSafety.IsPathInsideDirectory(Path.Combine(root, "a.json"), root));
        Assert.True(PathSafety.IsPathInsideDirectory(Path.Combine(root, "sub", "a.json"), root + Path.DirectorySeparatorChar));
        Assert.False(PathSafety.IsPathInsideDirectory(Path.Combine(root, "..", "a.json"), root));
        Assert.False(PathSafety.IsPathInsideDirectory(root + "Sibling" + Path.DirectorySeparatorChar + "a.json", root));
        Assert.False(PathSafety.IsPathInsideDirectory(root, root));
    }

    [Fact]
    public void GetAraFileName_FallsBackWhenNamesAreUnusable()
    {
        var level = new LevelLayoutBlock { Name = "CON" };
        var expedition = new ExpeditionBlock();
        expedition.Descriptive.Prefix = "..";
        expedition.Descriptive.PublicName = "   ";

        Assert.Equal("LevelLayout_42_Secondary.json",
            AraLevelLayoutService.GetAraFileName(level, expedition, 42, SectorType.Secondary));
    }

    [Fact]
    public void GetAraFileName_SanitizesPathCharactersInPrefix()
    {
        var level = new LevelLayoutBlock { Name = "Level" };
        var expedition = new ExpeditionBlock();
        expedition.Descriptive.Prefix = "..\\..\\R1A1";

        string fileName = AraLevelLayoutService.GetAraFileName(level, expedition, 1);

        Assert.Equal(".._.._R1A1.json", fileName);
        Assert.True(PathSafety.IsSafeFileNameComponent(fileName));
    }
}
