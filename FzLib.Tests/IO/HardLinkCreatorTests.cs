using System;
using System.IO;
using FzLib.IO;
using Xunit;

namespace FzLib.Tests.IO;

public class HardLinkCreatorTests
{
    private static byte[] SampleBytes(int count)
    {
        byte[] data = new byte[count];
        for (int i = 0; i < count; i++)
        {
            data[i] = (byte)(i * 17 % 251);
        }
        return data;
    }

    [Fact]
    public void CreateHardLink_CreatesLinkSharingContent()
    {
        using var temp = new TempDirectory();
        byte[] data = SampleBytes(128);
        string source = temp.WriteFile("source.bin", data);
        string link = Path.Combine(temp.Root, "link.bin");

        HardLinkCreator.CreateHardLink(link, source);

        Assert.True(File.Exists(link));
        Assert.Equal(data, File.ReadAllBytes(link));
        Assert.Equal(new FileInfo(source).Length, new FileInfo(link).Length);
    }

    [Fact]
    public void CreateHardLink_SourceMissing_ThrowsFileNotFoundException()
    {
        using var temp = new TempDirectory();
        string source = Path.Combine(temp.Root, "missing.bin");
        string link = Path.Combine(temp.Root, "link.bin");

        Assert.Throws<FileNotFoundException>(() => HardLinkCreator.CreateHardLink(link, source));
        Assert.False(File.Exists(link));
    }

    [Fact]
    public void CreateHardLink_LinkAlreadyExists_ThrowsIOException()
    {
        using var temp = new TempDirectory();
        string source = temp.WriteFile("source.bin", SampleBytes(8));
        string link = temp.WriteFile("link.bin", SampleBytes(8));

        Assert.Throws<IOException>(() => HardLinkCreator.CreateHardLink(link, source));
    }

    [Fact]
    public void CreateHardLink_LinkPathIsExistingDirectory_ThrowsIOException()
    {
        using var temp = new TempDirectory();
        string source = temp.WriteFile("source.bin", SampleBytes(8));
        string link = temp.CreateDir("link-dir");

        Assert.Throws<IOException>(() => HardLinkCreator.CreateHardLink(link, source));
    }

    [Fact]
    public void CreateHardLink_DifferentRoots_ThrowsIOException()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        using var temp = new TempDirectory();
        string source = temp.WriteFile("source.bin", SampleBytes(8));
        string root = Path.GetPathRoot(temp.Root);
        string otherRoot = root.Equals(@"C:\", StringComparison.OrdinalIgnoreCase) ? @"D:\" : @"C:\";
        string link = Path.Combine(otherRoot, "FzLibTests_" + Guid.NewGuid().ToString("N") + ".bin");

        Assert.Throws<IOException>(() => HardLinkCreator.CreateHardLink(link, source));
    }

    [Fact]
    public void CreateHardLink_DriveLetterWithDifferentCase_ShouldSucceed()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        using var temp = new TempDirectory();
        string source = temp.WriteFile("source.bin", SampleBytes(8));
        string sourceRoot = Path.GetPathRoot(source);
        string link = Path.Combine(
            sourceRoot.ToLowerInvariant(),
            Path.GetRelativePath(sourceRoot, Path.Combine(temp.Root, "link.bin")));

        HardLinkCreator.CreateHardLink(link, source);

        Assert.True(File.Exists(link));
    }
}
