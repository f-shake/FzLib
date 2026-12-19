using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FzLib.IO;
using Xunit;

namespace FzLib.Tests.IO;

public class FileNameHelperTests
{
    [Fact]
    public void GenerateUniquePath_UnusedPath_ReturnsSamePath()
    {
        using var temp = new TempDirectory();
        string desired = Path.Combine(temp.Root, "file.txt");
        var used = new HashSet<string>();

        Assert.Equal(desired, FileNameHelper.GenerateUniquePath(desired, used));
    }

    [Fact]
    public void GenerateUniquePath_UsedPath_AppendsCounter()
    {
        using var temp = new TempDirectory();
        string desired = Path.Combine(temp.Root, "file.txt");
        var used = new HashSet<string> { desired };

        Assert.Equal(Path.Combine(temp.Root, "file (2).txt"), FileNameHelper.GenerateUniquePath(desired, used));
    }

    [Fact]
    public void GenerateUniquePath_SkipsAlreadyUsedCounters()
    {
        using var temp = new TempDirectory();
        string desired = Path.Combine(temp.Root, "file.txt");
        var used = new HashSet<string>
        {
            desired,
            Path.Combine(temp.Root, "file (2).txt"),
            Path.Combine(temp.Root, "file (3).txt"),
        };

        Assert.Equal(Path.Combine(temp.Root, "file (4).txt"), FileNameHelper.GenerateUniquePath(desired, used));
    }

    [Fact]
    public void GenerateUniquePath_CustomSuffixAndFirstCounter()
    {
        using var temp = new TempDirectory();
        string desired = Path.Combine(temp.Root, "file.txt");
        var used = new HashSet<string> { desired };

        Assert.Equal(
            Path.Combine(temp.Root, "file_1.txt"),
            FileNameHelper.GenerateUniquePath(desired, used, suffixTemplate: "_{0}", firstCounter: 1));
    }

    [Fact]
    public void GenerateUniquePath_PathWithoutDirectory_AppendsCounter()
    {
        var used = new HashSet<string> { "file.txt" };

        Assert.Equal("file (2).txt", FileNameHelper.GenerateUniquePath("file.txt", used));
    }

    [Fact]
    public void GenerateUniquePath_MultipleExtensions_KeepsOnlyLastExtension()
    {
        using var temp = new TempDirectory();
        string desired = Path.Combine(temp.Root, "archive.tar.gz");
        var used = new HashSet<string> { desired };

        Assert.Equal(
            Path.Combine(temp.Root, "archive.tar (2).gz"),
            FileNameHelper.GenerateUniquePath(desired, used));
    }

    [Fact]
    public void GetDirNames_SplitsLinesAndRemovesEmptyEntries()
    {
        using var temp = new TempDirectory();
        string first = temp.CreateDir("one");
        string second = temp.CreateDir("two");
        string text = string.Join(Environment.NewLine, first, string.Empty, second, string.Empty);

        string[] names = FileNameHelper.GetDirNames(text);

        Assert.Equal(new[] { first, second }, names);
    }

    [Fact]
    public void GetDirNames_ChecksExistenceByDefault()
    {
        using var temp = new TempDirectory();
        string missing = Path.Combine(temp.Root, "missing");

        Assert.Throws<FileNotFoundException>(() => FileNameHelper.GetDirNames(missing));
        Assert.Equal(new[] { missing }, FileNameHelper.GetDirNames(missing, checkExist: false));
    }

    [Fact]
    public void GetDirNames_EmptyText_ReturnsEmptyArray()
    {
        Assert.Empty(FileNameHelper.GetDirNames(string.Empty));
    }

    [Fact]
    public void GetFileNames_SplitsLinesAndChecksExistence()
    {
        using var temp = new TempDirectory();
        string first = temp.WriteTextFile("one.txt", "1");
        string second = temp.WriteTextFile("two.txt", "2");
        string text = string.Join(Environment.NewLine, first, string.Empty, second, string.Empty);

        Assert.Equal(new[] { first, second }, FileNameHelper.GetFileNames(text));

        string missing = Path.Combine(temp.Root, "missing.txt");
        Assert.Throws<FileNotFoundException>(() => FileNameHelper.GetFileNames(missing));
        Assert.Equal(new[] { missing }, FileNameHelper.GetFileNames(missing, checkExist: false));
        Assert.Empty(FileNameHelper.GetFileNames(string.Empty));
    }

    [Fact]
    public void GetValidFileName_ValidName_ReturnsSameValue()
    {
        Assert.Equal("report.txt", FileNameHelper.GetValidFileName("report.txt"));
        Assert.Equal("中文 文件名", FileNameHelper.GetValidFileName("中文 文件名"));
    }

    [Fact]
    public void GetValidFileName_InvalidCharacters_ReplacedWithUnderscore()
    {
        Assert.Equal("a_b", FileNameHelper.GetValidFileName("a/b"));

        char invalid = Path.GetInvalidFileNameChars().First();
        Assert.Equal("a_b", FileNameHelper.GetValidFileName("a" + invalid + "b"));
    }

    [Fact]
    public void GetValidFileName_TrimsSpacesAndTrailingDots()
    {
        Assert.Equal("report.txt", FileNameHelper.GetValidFileName("  report.txt  "));
        Assert.Equal("report.txt", FileNameHelper.GetValidFileName("report.txt."));
        Assert.Equal("name", FileNameHelper.GetValidFileName("name.. "));
    }

    [Fact]
    public void GetValidFileName_OnlyDots_ReturnsDefaultName()
    {
        Assert.Equal("未命名", FileNameHelper.GetValidFileName("..."));
        Assert.Equal("自定义", FileNameHelper.GetValidFileName(".", defaultName: "自定义"));
    }

    [Fact]
    public void GetValidFileName_TooLong_TruncatesTo255()
    {
        string tooLong = new('a', 300);
        string result = FileNameHelper.GetValidFileName(tooLong);
        Assert.Equal(255, result.Length);
        Assert.Equal(new string('a', 255), result);

        string exact = new('b', 255);
        Assert.Equal(exact, FileNameHelper.GetValidFileName(exact));
    }

    [Fact]
    public void GetValidFileName_NullOrWhitespace_Throws()
    {
        Assert.ThrowsAny<ArgumentException>(() => FileNameHelper.GetValidFileName(null));
        Assert.ThrowsAny<ArgumentException>(() => FileNameHelper.GetValidFileName(string.Empty));
        Assert.ThrowsAny<ArgumentException>(() => FileNameHelper.GetValidFileName("   "));
    }
}
