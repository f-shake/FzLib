using System;
using System.Collections.Generic;
using System.IO;
using FzLib.IO;
using Xunit;

namespace FzLib.Tests.IO;

public class FileFilterRuleTests
{
    private static readonly string DefaultExcludeFiles =
        string.Join(Environment.NewLine, "Thumbs.db", "Thumb.db", "desktop.ini");

    private static string TestPath(params string[] segments)
    {
        return string.Join(Path.DirectorySeparatorChar, segments);
    }

    [Fact]
    public void Defaults_AreAsExpected()
    {
        var rule = new FileFilterRule();

        Assert.True(rule.IsEnabled);
        Assert.False(rule.UseRegex);
        Assert.Equal(DefaultExcludeFiles, rule.ExcludeFiles);
        Assert.Equal("$*", rule.ExcludeFolders);
        Assert.Equal(string.Empty, rule.ExcludePaths);
        Assert.Equal("*", rule.IncludeFiles);
        Assert.Equal("*", rule.IncludeFolders);
        Assert.Equal("*", rule.IncludePaths);
    }

    [Fact]
    public void Properties_RaisePropertyChangedOnlyWhenValueChanges()
    {
        var rule = new FileFilterRule();
        var changed = new List<string>();
        rule.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        rule.IsEnabled = false;
        rule.ExcludeFiles = "*.tmp";
        rule.ExcludeFolders = "obj";
        rule.ExcludePaths = "*/bin/*";
        rule.IncludeFiles = "*.txt";
        rule.IncludeFolders = "src";
        rule.IncludePaths = "*/src/*";

        Assert.Equal(new[]
        {
            nameof(FileFilterRule.IsEnabled),
            nameof(FileFilterRule.ExcludeFiles),
            nameof(FileFilterRule.ExcludeFolders),
            nameof(FileFilterRule.ExcludePaths),
            nameof(FileFilterRule.IncludeFiles),
            nameof(FileFilterRule.IncludeFolders),
            nameof(FileFilterRule.IncludePaths),
        }, changed);

        changed.Clear();
        rule.IsEnabled = false;
        rule.ExcludeFiles = "*.tmp";
        rule.ExcludeFolders = "obj";
        rule.ExcludePaths = "*/bin/*";
        rule.IncludeFiles = "*.txt";
        rule.IncludeFolders = "src";
        rule.IncludePaths = "*/src/*";

        Assert.Empty(changed);
    }

    [Fact]
    public void UseRegex_Enabling_ConvertsDefaultWildcardSettings()
    {
        var rule = new FileFilterRule();
        var changed = new List<string>();
        rule.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        rule.UseRegex = true;

        Assert.True(rule.UseRegex);
        Assert.Equal(".*", rule.IncludeFiles);
        Assert.Equal(".*", rule.IncludeFolders);
        Assert.Equal(".*", rule.IncludePaths);
        Assert.NotEqual(DefaultExcludeFiles, rule.ExcludeFiles);
        Assert.NotEqual("$*", rule.ExcludeFolders);
        Assert.Equal(string.Empty, rule.ExcludePaths);
        Assert.Contains(nameof(FileFilterRule.UseRegex), changed);
        Assert.Contains(nameof(FileFilterRule.IncludeFiles), changed);
        Assert.Contains(nameof(FileFilterRule.IncludeFolders), changed);
        Assert.Contains(nameof(FileFilterRule.IncludePaths), changed);
        Assert.Contains(nameof(FileFilterRule.ExcludeFiles), changed);
        Assert.Contains(nameof(FileFilterRule.ExcludeFolders), changed);

        changed.Clear();
        rule.UseRegex = true;
        Assert.Empty(changed);
    }

    [Fact]
    public void UseRegex_Disabling_RestoresDefaults()
    {
        var rule = new FileFilterRule { UseRegex = true };

        rule.UseRegex = false;

        Assert.False(rule.UseRegex);
        Assert.Equal("*", rule.IncludeFiles);
        Assert.Equal("*", rule.IncludeFolders);
        Assert.Equal("*", rule.IncludePaths);
        Assert.Equal(DefaultExcludeFiles, rule.ExcludeFiles);
        Assert.Equal("$*", rule.ExcludeFolders);
        Assert.Equal(string.Empty, rule.ExcludePaths);
    }

    [Fact]
    public void UseRegex_Enabling_CustomValuesArePreserved_AndNewLinesRemoved()
    {
        var rule = new FileFilterRule
        {
            IncludeFiles = ".*",
            IncludeFolders = "*.src",
            IncludePaths = "a" + Environment.NewLine + "b",
            ExcludeFiles = "*.tmp",
            ExcludeFolders = "*.obj",
            ExcludePaths = "c" + Environment.NewLine + "d",
        };

        rule.UseRegex = true;

        Assert.Equal(".*", rule.IncludeFiles);
        Assert.Equal("*.src", rule.IncludeFolders);
        Assert.Equal("ab", rule.IncludePaths);
        Assert.Equal("*.tmp", rule.ExcludeFiles);
        Assert.Equal("*.obj", rule.ExcludeFolders);
        Assert.Equal("cd", rule.ExcludePaths);

        rule.UseRegex = false;

        Assert.Equal("*", rule.IncludeFiles);
        Assert.Equal("*.src", rule.IncludeFolders);
        Assert.Equal("ab", rule.IncludePaths);
        Assert.Equal("*.tmp", rule.ExcludeFiles);
        Assert.Equal("*.obj", rule.ExcludeFolders);
        Assert.Equal("cd", rule.ExcludePaths);
    }

    [Fact]
    public void UseRegex_DefaultExcludeRules_ShouldMatchWildcardSemanticsExactly()
    {
        var rule = new FileFilterRule { UseRegex = true };
        var helper = new FileFilterHelper(rule);

        Assert.False(helper.IsMatched(TestPath("C:", "data", "Thumbs.db")));
        Assert.False(helper.IsMatched(TestPath("C:", "data", "Thumb.db")));
        Assert.False(helper.IsMatched(TestPath("C:", "data", "desktop.ini")));
        Assert.True(helper.IsMatched(TestPath("C:", "data", "Thumbs.db.bak")));
        Assert.True(helper.IsMatched(TestPath("C:", "data", "foo-desktop.ini")));
        Assert.True(helper.IsMatched(TestPath("C:", "data", "a$b", "file.txt")));
    }

    [Fact]
    public void UseRegex_LegacyDefaultPatterns_ShouldUseCorrectedBehaviorAndRestoreWildcards()
    {
        const string legacyFiles = @"^(Thumbs?\.db)|(desktop.ini)$";
        const string legacyFolders = @"\$.*";
        var rule = new FileFilterRule
        {
            UseRegex = true,
            ExcludeFiles = legacyFiles,
            ExcludeFolders = legacyFolders
        };
        var helper = new FileFilterHelper(rule);

        Assert.False(helper.IsMatched(TestPath("C:", "data", "Thumbs.db")));
        Assert.False(helper.IsMatched(TestPath("C:", "data", "desktop.ini")));
        Assert.True(helper.IsMatched(TestPath("C:", "data", "Thumbs.db.bak")));
        Assert.True(helper.IsMatched(TestPath("C:", "data", "a$b", "file.txt")));

        rule.UseRegex = false;
        Assert.Equal(DefaultExcludeFiles, rule.ExcludeFiles);
        Assert.Equal("$*", rule.ExcludeFolders);
    }
}
