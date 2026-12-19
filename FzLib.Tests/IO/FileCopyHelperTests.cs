using System;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using FzLib.IO;
using Xunit;

namespace FzLib.Tests.IO;

public class FileCopyHelperTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private static byte[] SampleBytes(int count)
    {
        byte[] data = new byte[count];
        for (int i = 0; i < count; i++)
        {
            data[i] = (byte)(i * 31 % 251);
        }
        return data;
    }

    [Fact]
    public async Task CopyFileAsync_CopiesContent()
    {
        using var temp = new TempDirectory();
        byte[] data = SampleBytes(1024);
        string source = temp.WriteFile("source.bin", data);
        string destination = Path.Combine(temp.Root, "nested", "destination.bin");

        byte[] hash = await FileCopyHelper.CopyFileAsync(source, destination).WaitAsync(Timeout);

        Assert.Null(hash);
        Assert.True(File.Exists(destination));
        Assert.Equal(data, File.ReadAllBytes(destination));
    }

    [Fact]
    public async Task CopyFileAsync_WhenProgressThrows_ShouldNotHangProducer()
    {
        using var temp = new TempDirectory();
        string source = temp.WriteFile("source.bin", SampleBytes(4096));
        string destination = Path.Combine(temp.Root, "destination.bin");
        var progress = new CollectingProgress<FileProcessProgress>
        {
            OnReport = _ => throw new InvalidOperationException("进度回调失败")
        };

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            FileCopyHelper.CopyFileAsync(source, destination, bufferSize: 16, progress: progress)
                .WaitAsync(Timeout));
        Assert.False(File.Exists(destination));
    }

    [Fact]
    public async Task CopyFileAsync_WithSameSourceAndDestination_ShouldNotDeleteSource()
    {
        using var temp = new TempDirectory();
        string path = temp.WriteFile("source.bin", SampleBytes(128));

        await Assert.ThrowsAsync<ArgumentException>(() =>
            FileCopyHelper.CopyFileAsync(path, path).WaitAsync(Timeout));

        Assert.True(File.Exists(path));
    }

    [Fact]
    public async Task CopyFileAsync_PreservesLastWriteTime()
    {
        using var temp = new TempDirectory();
        byte[] data = SampleBytes(1024);
        string source = temp.WriteFile("source.bin", data);
        DateTime lastWriteTime = new(2020, 2, 3, 4, 5, 6, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(source, lastWriteTime);
        string destination = Path.Combine(temp.Root, "destination.bin");

        await FileCopyHelper.CopyFileAsync(source, destination).WaitAsync(Timeout);

        Assert.Equal(lastWriteTime, File.GetLastWriteTimeUtc(destination));
    }

    [Fact]
    public async Task CopyFileAsync_OverwritesExistingDestination()
    {
        using var temp = new TempDirectory();
        byte[] data = SampleBytes(512);
        string source = temp.WriteFile("source.bin", data);
        string destination = temp.WriteTextFile("destination.bin", "旧内容");

        await FileCopyHelper.CopyFileAsync(source, destination).WaitAsync(Timeout);

        Assert.Equal(data, File.ReadAllBytes(destination));
    }

    [Fact]
    public async Task CopyFileAsync_WithSmallBufferAndSha256_ReturnsSourceHash()
    {
        using var temp = new TempDirectory();
        byte[] data = SampleBytes(1000);
        string source = temp.WriteFile("source.bin", data);
        string destination = Path.Combine(temp.Root, "copy.bin");

        byte[] hash = await FileCopyHelper.CopyFileAsync(
            source, destination, bufferSize: 16, hashAlgorithmType: HashAlgorithmType.SHA256).WaitAsync(Timeout);

        Assert.Equal(SHA256.HashData(data), hash);
        Assert.Equal(data, File.ReadAllBytes(destination));
    }

    [Fact]
    public async Task CopyFileAsync_EmptyFile_ProducesEmptyDestinationAndEmptyHash()
    {
        using var temp = new TempDirectory();
        string source = temp.WriteFile("empty.bin", Array.Empty<byte>());
        string destination = Path.Combine(temp.Root, "copy.bin");

        byte[] hash = await FileCopyHelper.CopyFileAsync(
            source, destination, hashAlgorithmType: HashAlgorithmType.SHA1).WaitAsync(Timeout);

        Assert.Equal(SHA1.HashData(Array.Empty<byte>()), hash);
        Assert.Empty(File.ReadAllBytes(destination));
    }

    [Fact]
    public async Task CopyFileAsync_ReportsProgress()
    {
        using var temp = new TempDirectory();
        byte[] data = SampleBytes(100);
        string source = temp.WriteFile("source.bin", data);
        string destination = Path.Combine(temp.Root, "copy.bin");
        var progress = new CollectingProgress<FileProcessProgress>();

        await FileCopyHelper.CopyFileAsync(source, destination, bufferSize: 16, progress: progress).WaitAsync(Timeout);

        FileProcessProgress[] reports = progress.Snapshot();
        Assert.NotEmpty(reports);
        Assert.All(reports, r =>
        {
            Assert.Equal(source, r.SourceFilePath);
            Assert.Equal(destination, r.DestinationFilePath);
            Assert.Equal(data.Length, r.TotalBytes);
            Assert.InRange(r.Percentage, 0, 100);
        });
        for (int i = 1; i < reports.Length; i++)
        {
            Assert.True(reports[i].ProcessedBytes >= reports[i - 1].ProcessedBytes);
        }
        Assert.Equal(data.Length, reports[^1].ProcessedBytes);
        Assert.Equal(100d, reports[^1].Percentage);
    }

    [Fact]
    public async Task CopyFileAsync_MissingSource_ThrowsFileNotFoundException()
    {
        using var temp = new TempDirectory();
        string source = Path.Combine(temp.Root, "missing.bin");
        string destination = Path.Combine(temp.Root, "copy.bin");

        await Assert.ThrowsAsync<FileNotFoundException>(() =>
            FileCopyHelper.CopyFileAsync(source, destination).WaitAsync(Timeout));

        Assert.False(File.Exists(destination));
    }

    [Fact]
    public async Task CopyFileAsync_PreCanceledToken_ThrowsAndDeletesDestination()
    {
        using var temp = new TempDirectory();
        string source = temp.WriteFile("source.bin", SampleBytes(1024));
        string destination = Path.Combine(temp.Root, "copy.bin");
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            FileCopyHelper.CopyFileAsync(source, destination, cancellationToken: cts.Token).WaitAsync(Timeout));

        Assert.False(File.Exists(destination));
    }

    [Fact]
    public async Task CopyDirectoryAsync_CopiesNestedFiles()
    {
        using var temp = new TempDirectory();
        temp.WriteTextFile(Path.Combine("source", "a.txt"), "A");
        byte[] data = SampleBytes(300);
        temp.WriteFile(Path.Combine("source", "sub", "b.bin"), data);
        temp.WriteTextFile(Path.Combine("source", "sub", "deep", "c.txt"), "C");
        string source = Path.Combine(temp.Root, "source");
        string destination = Path.Combine(temp.Root, "destination");

        await FileCopyHelper.CopyDirectoryAsync(source, destination, bufferSize: 16).WaitAsync(Timeout);

        Assert.Equal("A", File.ReadAllText(Path.Combine(destination, "a.txt")));
        Assert.Equal(data, File.ReadAllBytes(Path.Combine(destination, "sub", "b.bin")));
        Assert.Equal("C", File.ReadAllText(Path.Combine(destination, "sub", "deep", "c.txt")));
    }

    [Fact]
    public async Task CopyDirectoryAsync_ExistingDestination_KeepsUnrelatedFiles()
    {
        using var temp = new TempDirectory();
        temp.WriteTextFile(Path.Combine("source", "a.txt"), "new");
        temp.WriteTextFile(Path.Combine("destination", "keep.txt"), "keep");
        string source = Path.Combine(temp.Root, "source");
        string destination = Path.Combine(temp.Root, "destination");

        await FileCopyHelper.CopyDirectoryAsync(source, destination).WaitAsync(Timeout);

        Assert.Equal("new", File.ReadAllText(Path.Combine(destination, "a.txt")));
        Assert.Equal("keep", File.ReadAllText(Path.Combine(destination, "keep.txt")));
    }

    [Fact]
    public async Task CopyDirectoryAsync_CustomEnumerationOptions_CopiesOnlyTopLevel()
    {
        using var temp = new TempDirectory();
        temp.WriteTextFile(Path.Combine("source", "a.txt"), "A");
        temp.WriteTextFile(Path.Combine("source", "sub", "b.txt"), "B");
        string source = Path.Combine(temp.Root, "source");
        string destination = Path.Combine(temp.Root, "destination");
        var options = new EnumerationOptions
        {
            RecurseSubdirectories = false,
            IgnoreInaccessible = true,
        };

        await FileCopyHelper.CopyDirectoryAsync(source, destination, enumerationOptions: options).WaitAsync(Timeout);

        Assert.True(File.Exists(Path.Combine(destination, "a.txt")));
        Assert.False(File.Exists(Path.Combine(destination, "sub", "b.txt")));
    }

    [Fact]
    public async Task CopyDirectoryAsync_MissingSource_ThrowsDirectoryNotFoundException()
    {
        using var temp = new TempDirectory();
        string source = Path.Combine(temp.Root, "missing");
        string destination = Path.Combine(temp.Root, "destination");

        await Assert.ThrowsAsync<DirectoryNotFoundException>(() =>
            FileCopyHelper.CopyDirectoryAsync(source, destination).WaitAsync(Timeout));

        Assert.False(Directory.Exists(destination));
    }

    [Fact]
    public async Task CopyDirectoryAsync_ReportsFinalProgress()
    {
        using var temp = new TempDirectory();
        temp.WriteTextFile(Path.Combine("source", "a.txt"), "12345");
        temp.WriteFile(Path.Combine("source", "sub", "b.bin"), SampleBytes(100));
        string source = Path.Combine(temp.Root, "source");
        string destination = Path.Combine(temp.Root, "destination");
        var progress = new CollectingProgress<DirectoryProcessProgress>();

        await FileCopyHelper.CopyDirectoryAsync(source, destination, bufferSize: 16, progress: progress).WaitAsync(Timeout);

        DirectoryProcessProgress[] reports = progress.Snapshot();
        Assert.Contains(reports, r =>
            r.SourceDirPath == source
            && r.DestinationDirPath == destination
            && r.TotalBytes == 105
            && r.ProcessedBytes == 105
            && r.Percentage == 100d);
    }

    [Fact]
    public async Task CopyDirectoryAsync_Progress_ShouldBeMonotonicAndWithinBounds()
    {
        using var temp = new TempDirectory();
        temp.WriteFile(Path.Combine("source", "a.bin"), SampleBytes(300));
        temp.WriteFile(Path.Combine("source", "sub", "b.bin"), SampleBytes(700));
        string source = Path.Combine(temp.Root, "source");
        string destination = Path.Combine(temp.Root, "destination");
        var progress = new CollectingProgress<DirectoryProcessProgress>();

        await FileCopyHelper.CopyDirectoryAsync(
            source, destination, bufferSize: 16, progress: progress).WaitAsync(Timeout);

        DirectoryProcessProgress[] reports = progress.Snapshot();
        Assert.NotEmpty(reports);
        Assert.All(reports, r => Assert.InRange(r.Percentage, 0, 100));
        for (int i = 1; i < reports.Length; i++)
        {
            Assert.True(reports[i].ProcessedBytes >= reports[i - 1].ProcessedBytes,
                $"第{i}条进度倒退：{reports[i - 1].ProcessedBytes} -> {reports[i].ProcessedBytes}");
        }
        Assert.Equal(1000, reports[^1].ProcessedBytes);
    }

    [Fact]
    public async Task CopyDirectoryAsync_PreCanceledToken_ThrowsOperationCanceledException()
    {
        using var temp = new TempDirectory();
        temp.WriteTextFile(Path.Combine("source", "a.txt"), "A");
        string source = Path.Combine(temp.Root, "source");
        string destination = Path.Combine(temp.Root, "destination");
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            FileCopyHelper.CopyDirectoryAsync(source, destination, cancellationToken: cts.Token).WaitAsync(Timeout));
    }
}
