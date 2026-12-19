using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FzLib.IO;
using Xunit;

namespace FzLib.Tests.IO;

public class FileSystemExtensionTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private static void CreateSampleTree(TempDirectory temp)
    {
        temp.WriteTextFile("a.txt", "a");
        temp.WriteTextFile("b.log", "bb");
        temp.WriteTextFile(Path.Combine("sub", "c.txt"), "ccc");
        temp.WriteTextFile(Path.Combine("sub", "deep", "d.bin"), "dddd");
        temp.CreateDir(Path.Combine("sub", "empty"));
        temp.CreateDir("other");
        temp.WriteTextFile(Path.Combine("$RECYCLE.BIN", "e.txt"), "e");
    }

    [Fact]
    public void GetEnumerationOptions_Defaults()
    {
        using var temp = new TempDirectory();
        EnumerationOptions options = new DirectoryInfo(temp.Root).GetEnumerationOptions();

        Assert.True(options.IgnoreInaccessible);
        Assert.Equal((FileAttributes)0, options.AttributesToSkip);
        Assert.True(options.RecurseSubdirectories);
        Assert.Equal(MatchCasing.PlatformDefault, options.MatchCasing);
    }

    [Fact]
    public void GetEnumerationOptions_Custom()
    {
        using var temp = new TempDirectory();
        EnumerationOptions options = new DirectoryInfo(temp.Root)
            .GetEnumerationOptions(includingSubDirs: false, matchCasing: MatchCasing.CaseSensitive);

        Assert.False(options.RecurseSubdirectories);
        Assert.Equal(MatchCasing.CaseSensitive, options.MatchCasing);
    }

    [Fact]
    public void EnumerateFiles_WithoutFilter_ReturnsAllRecursiveFiles()
    {
        using var temp = new TempDirectory();
        CreateSampleTree(temp);

        string[] names = new DirectoryInfo(temp.Root)
            .EnumerateFiles(skipRecycleBin: true)
            .Select(f => f.Name)
            .OrderBy(n => n, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(new[] { "a.txt", "b.log", "c.txt", "d.bin" }, names);
    }

    [Fact]
    public void EnumerateFiles_SkipRecycleBin_ControlsRecycleBinEntries()
    {
        using var temp = new TempDirectory();
        CreateSampleTree(temp);
        var directory = new DirectoryInfo(temp.Root);

        string[] skipped = directory.EnumerateFiles(skipRecycleBin: true).Select(f => f.Name).ToArray();
        string[] included = directory.EnumerateFiles(skipRecycleBin: false).Select(f => f.Name).ToArray();

        Assert.DoesNotContain("e.txt", skipped);
        Assert.Contains("e.txt", included);
    }

    [Fact]
    public void EnumerateDirectories_ReturnsRecursiveDirectories()
    {
        using var temp = new TempDirectory();
        CreateSampleTree(temp);
        var directory = new DirectoryInfo(temp.Root);

        string[] names = directory.EnumerateDirectories(skipRecycleBin: true)
            .Select(d => d.Name)
            .OrderBy(n => n, StringComparer.Ordinal)
            .ToArray();
        Assert.Equal(new[] { "deep", "empty", "other", "sub" }, names);

        string[] allNames = directory.EnumerateDirectories(skipRecycleBin: false)
            .Select(d => d.Name)
            .OrderBy(n => n, StringComparer.Ordinal)
            .ToArray();
        Assert.Contains("$RECYCLE.BIN", allNames);
    }

    [Fact]
    public void EnumerateFileSystemInfos_ReturnsFilesAndDirectories()
    {
        using var temp = new TempDirectory();
        CreateSampleTree(temp);

        FileSystemInfo[] infos = new DirectoryInfo(temp.Root).EnumerateFileSystemInfos(skipRecycleBin: true).ToArray();

        Assert.Equal(8, infos.Length);
        Assert.Contains(infos, i => i is FileInfo && i.Name == "a.txt");
        Assert.Contains(infos, i => i is DirectoryInfo && i.Name == "sub");
        Assert.DoesNotContain(infos, i => i.Name == "e.txt");
    }

    [Fact]
    public void EnumerateFiles_WithWildcardFilter_AppliesFilter()
    {
        using var temp = new TempDirectory();
        CreateSampleTree(temp);
        var filter = new FileFilterRule { IncludeFiles = "*.txt" };

        string[] names = new DirectoryInfo(temp.Root)
            .EnumerateFiles(filter)
            .Select(f => f.Name)
            .OrderBy(n => n, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(new[] { "a.txt", "c.txt" }, names);
    }

    [Fact]
    public void EnumerateFiles_WithDefaultRule_ExcludesDefaultExcludedFiles()
    {
        using var temp = new TempDirectory();
        temp.WriteTextFile("a.txt", "a");
        temp.WriteTextFile("Thumbs.db", "t");
        temp.WriteTextFile(Path.Combine("sub", "c.txt"), "c");

        string[] names = new DirectoryInfo(temp.Root)
            .EnumerateFiles(new FileFilterRule())
            .Select(f => f.Name)
            .OrderBy(n => n, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(new[] { "a.txt", "c.txt" }, names);
    }

    [Fact]
    public void EnumerateFiles_PreCanceledToken_ThrowsOperationCanceledException()
    {
        using var temp = new TempDirectory();
        CreateSampleTree(temp);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        Assert.ThrowsAny<OperationCanceledException>(() =>
            new DirectoryInfo(temp.Root).EnumerateFiles(cancellationToken: cts.Token).ToList());
    }

    [Fact]
    public void GetLength_SumsAllFilesRecursively()
    {
        using var temp = new TempDirectory();
        temp.WriteFile("a.bin", new byte[10]);
        temp.WriteFile(Path.Combine("sub", "b.bin"), new byte[20]);
        temp.WriteFile(Path.Combine("sub", "deep", "c.bin"), new byte[30]);

        Assert.Equal(60, new DirectoryInfo(temp.Root).GetLength());
    }

    [Fact]
    public async Task GetLengthAsync_SumsAllFilesRecursively()
    {
        using var temp = new TempDirectory();
        temp.WriteFile("a.bin", new byte[10]);
        temp.WriteFile(Path.Combine("sub", "b.bin"), new byte[20]);

        long length = await new DirectoryInfo(temp.Root)
            .GetLengthAsync(CancellationToken.None)
            .WaitAsync(Timeout);

        Assert.Equal(30, length);
    }

    [Fact]
    public void GetLength_MissingDirectory_ThrowsDirectoryNotFoundException()
    {
        using var temp = new TempDirectory();
        var directory = new DirectoryInfo(Path.Combine(temp.Root, "missing"));

        Assert.Throws<DirectoryNotFoundException>(() => directory.GetLength());
    }

    [Fact]
    public async Task GetLengthAsync_MissingDirectory_ThrowsDirectoryNotFoundException()
    {
        using var temp = new TempDirectory();
        var directory = new DirectoryInfo(Path.Combine(temp.Root, "missing"));

        await Assert.ThrowsAsync<DirectoryNotFoundException>(() =>
            directory.GetLengthAsync(CancellationToken.None));
    }

    [Fact]
    public void GetLength_PreCanceledToken_ThrowsOperationCanceledException()
    {
        using var temp = new TempDirectory();
        temp.WriteFile("a.bin", new byte[1]);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        Assert.ThrowsAny<OperationCanceledException>(() =>
            new DirectoryInfo(temp.Root).GetLength(cts.Token));
    }

    [Fact]
    public async Task GetLengthAsync_PreCanceledToken_ThrowsOperationCanceledException()
    {
        using var temp = new TempDirectory();
        temp.WriteFile("a.bin", new byte[1]);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new DirectoryInfo(temp.Root).GetLengthAsync(cts.Token).WaitAsync(Timeout));
    }

    [Fact]
    public void GetLength_IncludesHiddenFiles()
    {
        using var temp = new TempDirectory();
        string hidden = temp.WriteFile("hidden.bin", new byte[7]);
        File.SetAttributes(hidden, File.GetAttributes(hidden) | FileAttributes.Hidden);

        Assert.Equal(7, new DirectoryInfo(temp.Root).GetLength());
    }

    [Fact]
    public void OpenWithDefault_MissingFile_ThrowsFileNotFoundException()
    {
        using var temp = new TempDirectory();
        var file = new FileInfo(Path.Combine(temp.Root, "missing.txt"));
        var directory = new DirectoryInfo(Path.Combine(temp.Root, "missing-dir"));

        Assert.Throws<FileNotFoundException>(() => file.OpenWithDefault());
        Assert.Throws<FileNotFoundException>(() => directory.OpenWithDefault());
    }
}
