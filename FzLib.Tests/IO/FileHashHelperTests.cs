using System;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using FzLib.IO;
using Xunit;

namespace FzLib.Tests.IO;

public class FileHashHelperTests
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

    private static byte[] ExpectedHash(HashAlgorithmType type, byte[] data) => type switch
    {
        HashAlgorithmType.MD5 => MD5.HashData(data),
        HashAlgorithmType.SHA1 => SHA1.HashData(data),
        HashAlgorithmType.SHA256 => SHA256.HashData(data),
        HashAlgorithmType.SHA384 => SHA384.HashData(data),
        HashAlgorithmType.SHA512 => SHA512.HashData(data),
        _ => throw new ArgumentOutOfRangeException(nameof(type)),
    };

    [Theory]
    [InlineData(HashAlgorithmType.MD5)]
    [InlineData(HashAlgorithmType.SHA1)]
    [InlineData(HashAlgorithmType.SHA256)]
    [InlineData(HashAlgorithmType.SHA384)]
    [InlineData(HashAlgorithmType.SHA512)]
    public async Task ComputeHashAsync_ReturnsExpectedHash(HashAlgorithmType type)
    {
        using var temp = new TempDirectory();
        byte[] data = SampleBytes(2048);
        string path = temp.WriteFile("data.bin", data);

        byte[] hash = await FileHashHelper.ComputeHashAsync(path, type).WaitAsync(Timeout);

        Assert.Equal(ExpectedHash(type, data), hash);
    }

    [Fact]
    public async Task ComputeHashAsync_DefaultAlgorithm_IsSha1()
    {
        using var temp = new TempDirectory();
        byte[] data = SampleBytes(300);
        string path = temp.WriteFile("data.bin", data);

        byte[] hash = await FileHashHelper.ComputeHashAsync(path).WaitAsync(Timeout);

        Assert.Equal(SHA1.HashData(data), hash);
    }

    [Fact]
    public async Task ComputeHashAsync_WithSmallBuffer_ReturnsExpectedHash()
    {
        using var temp = new TempDirectory();
        byte[] data = SampleBytes(1000);
        string path = temp.WriteFile("data.bin", data);

        byte[] hash = await FileHashHelper.ComputeHashAsync(
            path, HashAlgorithmType.SHA256, bufferSize: 13).WaitAsync(Timeout);

        Assert.Equal(SHA256.HashData(data), hash);
    }

    [Fact]
    public async Task ComputeHashAsync_WhenProgressThrows_ShouldNotHangProducer()
    {
        using var temp = new TempDirectory();
        string path = temp.WriteFile("data.bin", SampleBytes(4096));
        var progress = new CollectingProgress<FileProcessProgress>
        {
            OnReport = _ => throw new InvalidOperationException("进度回调失败")
        };

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            FileHashHelper.ComputeHashAsync(
                path, HashAlgorithmType.SHA256, bufferSize: 16, progress: progress)
                .WaitAsync(Timeout));
    }

    [Fact]
    public async Task ComputeHashAsync_ReportsProgress()
    {
        using var temp = new TempDirectory();
        byte[] data = SampleBytes(100);
        string path = temp.WriteFile("data.bin", data);
        var progress = new CollectingProgress<FileProcessProgress>();

        byte[] hash = await FileHashHelper.ComputeHashAsync(
            path, HashAlgorithmType.SHA1, bufferSize: 16, progress: progress).WaitAsync(Timeout);

        Assert.Equal(SHA1.HashData(data), hash);
        FileProcessProgress[] reports = progress.Snapshot();
        Assert.NotEmpty(reports);
        Assert.All(reports, r =>
        {
            Assert.Equal(path, r.SourceFilePath);
            Assert.Null(r.DestinationFilePath);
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
    public async Task ComputeHashStringAsync_ReturnsUppercaseHex()
    {
        using var temp = new TempDirectory();
        byte[] data = SampleBytes(500);
        string path = temp.WriteFile("data.bin", data);

        string hash = await FileHashHelper.ComputeHashStringAsync(
            path, HashAlgorithmType.SHA256).WaitAsync(Timeout);

        Assert.Equal(Convert.ToHexString(SHA256.HashData(data)), hash);
        Assert.Equal(hash.ToUpperInvariant(), hash);
    }

    [Fact]
    public async Task ComputeHashStringAsync_DefaultAlgorithm_IsSha1()
    {
        using var temp = new TempDirectory();
        byte[] data = SampleBytes(500);
        string path = temp.WriteFile("data.bin", data);

        string hash = await FileHashHelper.ComputeHashStringAsync(path).WaitAsync(Timeout);

        Assert.Equal(Convert.ToHexString(SHA1.HashData(data)), hash);
    }

    [Fact]
    public async Task ComputeHashAsync_MissingFile_ThrowsFileNotFoundException()
    {
        using var temp = new TempDirectory();
        string path = Path.Combine(temp.Root, "missing.bin");

        await Assert.ThrowsAsync<FileNotFoundException>(() =>
            FileHashHelper.ComputeHashAsync(path).WaitAsync(Timeout));
    }

    [Fact]
    public async Task ComputeHashAsync_PreCanceledToken_ThrowsOperationCanceledException()
    {
        using var temp = new TempDirectory();
        string path = temp.WriteFile("data.bin", SampleBytes(2048));
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            FileHashHelper.ComputeHashAsync(path, cancellationToken: cts.Token).WaitAsync(Timeout));
    }

    [Theory]
    [InlineData(HashAlgorithmType.MD5, 32)]
    [InlineData(HashAlgorithmType.SHA1, 40)]
    [InlineData(HashAlgorithmType.SHA256, 64)]
    [InlineData(HashAlgorithmType.SHA384, 96)]
    [InlineData(HashAlgorithmType.SHA512, 128)]
    public void IsValidHashString_ValidLengthAndHex_ReturnsTrue(HashAlgorithmType type, int length)
    {
        Assert.True(FileHashHelper.IsValidHashString(new string('a', length), type));
        Assert.True(FileHashHelper.IsValidHashString(new string('F', length), type));
        Assert.True(FileHashHelper.IsValidHashString(new string('0', length), type));
    }

    [Theory]
    [InlineData(HashAlgorithmType.MD5, 32)]
    [InlineData(HashAlgorithmType.SHA1, 40)]
    [InlineData(HashAlgorithmType.SHA256, 64)]
    [InlineData(HashAlgorithmType.SHA384, 96)]
    [InlineData(HashAlgorithmType.SHA512, 128)]
    public void IsValidHashString_WrongLength_ReturnsFalse(HashAlgorithmType type, int length)
    {
        Assert.False(FileHashHelper.IsValidHashString(new string('a', length - 1), type));
        Assert.False(FileHashHelper.IsValidHashString(new string('a', length + 1), type));
    }

    [Fact]
    public void IsValidHashString_InvalidCharacters_ReturnsFalse()
    {
        Assert.False(FileHashHelper.IsValidHashString(new string('g', 32), HashAlgorithmType.MD5));
        Assert.False(FileHashHelper.IsValidHashString(" " + new string('a', 31), HashAlgorithmType.MD5));
        Assert.False(FileHashHelper.IsValidHashString(new string('a', 31) + "G", HashAlgorithmType.MD5));
        Assert.False(FileHashHelper.IsValidHashString(new string('a', 31) + "-", HashAlgorithmType.MD5));
    }

    [Fact]
    public void IsValidHashString_NullOrEmpty_ReturnsFalse()
    {
        Assert.False(FileHashHelper.IsValidHashString(null, HashAlgorithmType.SHA1));
        Assert.False(FileHashHelper.IsValidHashString(string.Empty, HashAlgorithmType.SHA1));
    }

    [Fact]
    public void IsValidHashString_UnknownAlgorithm_ReturnsFalse()
    {
        Assert.False(FileHashHelper.IsValidHashString(new string('a', 40), (HashAlgorithmType)(-1)));
        Assert.False(FileHashHelper.IsValidHashString(new string('a', 40), (HashAlgorithmType)99));
    }
}
