using System;
using System.IO;
using System.Linq;
using FzLib.IO;
using Xunit;

namespace FzLib.Tests.IO;

public class FileFilterHelperTests
{
    private static string TestPath(params string[] segments)
    {
        return string.Join(Path.DirectorySeparatorChar, segments);
    }

    [Fact]
    public void IsMatched_DefaultRule_MatchesNormalFileAndExcludesDefaults()
    {
        var helper = new FileFilterHelper(new FileFilterRule());

        Assert.True(helper.IsMatched(TestPath("C:", "data", "file.txt")));
        Assert.False(helper.IsMatched(TestPath("C:", "data", "Thumbs.db")));
        Assert.False(helper.IsMatched(TestPath("C:", "data", "Thumb.db")));
        Assert.False(helper.IsMatched(TestPath("C:", "data", "desktop.ini")));
        Assert.True(helper.IsMatched(TestPath("C:", "data", "Thumbs.db.bak")));
    }

    [Fact]
    public void IsMatched_CustomFilePatterns_ApplyIncludeAndExclude()
    {
        var rule = new FileFilterRule
        {
            IncludeFiles = "*.txt" + Environment.NewLine + "*.md",
            ExcludeFiles = "secret*",
        };
        var helper = new FileFilterHelper(rule);

        Assert.True(helper.IsMatched(TestPath("C:", "data", "a.txt")));
        Assert.True(helper.IsMatched(TestPath("C:", "data", "readme.md")));
        Assert.False(helper.IsMatched(TestPath("C:", "data", "a.png")));
        Assert.False(helper.IsMatched(TestPath("C:", "data", "secret.txt")));
    }

    [Fact]
    public void IsMatched_CustomFolderPatterns_ApplyToParentFolders()
    {
        var rule = new FileFilterRule
        {
            IncludeFolders = "src" + Environment.NewLine + "lib",
            ExcludeFolders = "obj",
        };
        var helper = new FileFilterHelper(rule);

        Assert.True(helper.IsMatched(TestPath("C:", "project", "src", "a.txt")));
        Assert.True(helper.IsMatched(TestPath("C:", "lib", "b.txt")));
        Assert.False(helper.IsMatched(TestPath("C:", "project", "obj", "a.txt")));
        Assert.False(helper.IsMatched(TestPath("C:", "project", "other", "a.txt")));
    }

    [Fact]
    public void IsMatched_CustomPathPatterns_AreNormalizedToForwardSlash()
    {
        var excludeHelper = new FileFilterHelper(new FileFilterRule
        {
            ExcludePaths = @"C:\project\bin\*",
        });
        Assert.True(excludeHelper.IsMatched(TestPath("C:", "project", "src", "a.txt")));
        Assert.False(excludeHelper.IsMatched(TestPath("C:", "project", "bin", "a.txt")));

        var includeHelper = new FileFilterHelper(new FileFilterRule
        {
            IncludePaths = "*/src/*",
        });
        Assert.True(includeHelper.IsMatched(TestPath("C:", "project", "src", "a.txt")));
        Assert.False(includeHelper.IsMatched(TestPath("C:", "project", "lib", "a.txt")));
    }

    [Fact]
    public void IsMatched_ForDirectory_SkipsFileNameFilters()
    {
        var rule = new FileFilterRule
        {
            IncludeFiles = "*.txt",
            ExcludeFiles = "secret*",
        };
        var helper = new FileFilterHelper(rule);

        Assert.True(helper.IsMatched(TestPath("C:", "data", "folder.png"), isFile: false));
        Assert.True(helper.IsMatched(TestPath("C:", "data", "secret"), isFile: false));
        Assert.False(helper.IsMatched(TestPath("C:", "data", "secret"), isFile: true));
    }

    [Fact]
    public void Constructor_WhitespacePatterns_FallBackToAllowAll()
    {
        var helper = new FileFilterHelper(new FileFilterRule
        {
            IncludeFiles = "  ",
            IncludeFolders = " ",
            IncludePaths = " ",
            ExcludeFiles = " ",
            ExcludeFolders = " ",
            ExcludePaths = " ",
        });

        Assert.True(helper.IsMatched(TestPath("C:", "data", "file.bin")));
    }

    [Fact]
    public void IsMatched_RegexMode_AppliesRegexFilters()
    {
        var rule = new FileFilterRule
        {
            UseRegex = true,
            IncludeFiles = @"\.txt$",
            ExcludeFiles = @"^secret",
            IncludeFolders = @".*",
            ExcludeFolders = @"^obj$",
            IncludePaths = @".*",
            ExcludePaths = @"/bin/",
        };
        var helper = new FileFilterHelper(rule);

        Assert.True(helper.IsMatched(TestPath("C:", "project", "src", "a.txt")));
        Assert.False(helper.IsMatched(TestPath("C:", "project", "src", "a.log")));
        Assert.False(helper.IsMatched(TestPath("C:", "project", "src", "secret.txt")));
        Assert.False(helper.IsMatched(TestPath("C:", "project", "obj", "a.txt")));
        Assert.False(helper.IsMatched(TestPath("C:", "project", "bin", "a.txt")));
    }

    [Fact]
    public void IsMatched_RegexMode_CaseSensitivityFollowsPlatform()
    {
        var rule = new FileFilterRule
        {
            UseRegex = true,
            IncludeFiles = @"^a\.txt$",
        };
        var helper = new FileFilterHelper(rule);

        bool matched = helper.IsMatched(TestPath("C:", "data", "A.TXT"));

        Assert.Equal(OperatingSystem.IsWindows(), matched);
    }

    [Fact]
    public void Constructor_RegexWhitespacePatterns_AllowAll()
    {
        var helper = new FileFilterHelper(new FileFilterRule
        {
            UseRegex = true,
            IncludeFiles = " ",
            ExcludeFiles = " ",
            IncludeFolders = " ",
            ExcludeFolders = " ",
            IncludePaths = " ",
            ExcludePaths = " ",
        });

        Assert.True(helper.IsMatched(TestPath("C:", "data", "anything.xyz")));
    }

    [Fact]
    public void Constructor_InvalidRegex_ThrowsArgumentException()
    {
        var rule = new FileFilterRule
        {
            UseRegex = true,
            IncludeFiles = "[",
        };

        Assert.ThrowsAny<ArgumentException>(() => new FileFilterHelper(rule));
    }

    [Fact]
    public void IsMatched_EmptyPath_ThrowsArgumentException()
    {
        var helper = new FileFilterHelper(new FileFilterRule());

        Assert.ThrowsAny<ArgumentException>(() => helper.IsMatched(string.Empty, isFile: true));
        Assert.ThrowsAny<ArgumentException>(() => helper.IsMatched(string.Empty, isFile: false));
    }

    [Fact]
    public void IsMatched_FileSystemInfo_UsesAttributes()
    {
        using var temp = new TempDirectory();
        string file = temp.WriteTextFile("a.txt", "x");
        string thumbs = temp.WriteTextFile("Thumbs.db", "x");
        var helper = new FileFilterHelper(new FileFilterRule());

        Assert.True(helper.IsMatched(new FileInfo(file)));
        Assert.False(helper.IsMatched(new FileInfo(thumbs)));
        Assert.True(helper.IsMatched(new DirectoryInfo(temp.Root)));
    }

    [Fact]
    public void IsMatched_DefaultRule_ExcludesRecycleBinFolder()
    {
        var helper = new FileFilterHelper(new FileFilterRule());

        Assert.False(helper.IsMatched(TestPath("C:", "$RECYCLE.BIN", "a.txt")));
        Assert.True(helper.IsMatched(TestPath("C:", "data", "a.txt")));
    }

    [Theory]
    [InlineData("abc", "abc", true)]
    [InlineData("abc", "*", true)]
    [InlineData("abc", "a*", true)]
    [InlineData("abc", "*c", true)]
    [InlineData("abc", "*b*", true)]
    [InlineData("abc", "a?c", true)]
    [InlineData("abc", "??c", true)]
    [InlineData("abc", "a?d", false)]
    [InlineData("abc", "??", false)]
    [InlineData("abc", "ab", false)]
    [InlineData("abc", "abcd", false)]
    [InlineData("abc", "a**c", true)]
    [InlineData("abc", "***", true)]
    [InlineData("abc", "*d", false)]
    [InlineData("a", "?", true)]
    [InlineData("", "", true)]
    [InlineData("", "*", true)]
    [InlineData("", "?", false)]
    [InlineData("abc", "", false)]
    [InlineData("文件.txt", "*.txt", true)]
    [InlineData("file.txt", "*.txt", true)]
    [InlineData("file.txt.bak", "*.txt", false)]
    [InlineData("a*c", "a?c", true)]
    public void IsMatchedByPattern_ReturnsExpected(string text, string pattern, bool expected)
    {
        Assert.Equal(expected, FileFilterHelper.IsMatchedByPattern(text, pattern));
    }

    [Fact]
    public void IsMatchedByPattern_CaseSensitivity_FollowsPlatform()
    {
        Assert.Equal(
            OperatingSystem.IsWindows(),
            FileFilterHelper.IsMatchedByPattern("AbC.txt", "aBc.TXT"));
    }
}
