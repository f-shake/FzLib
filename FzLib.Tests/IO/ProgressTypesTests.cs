using FzLib.IO;
using Xunit;

namespace FzLib.Tests.IO;

public class ProgressTypesTests
{
    [Fact]
    public void FileProcessProgress_Default_IsZeroPercent()
    {
        FileProcessProgress progress = default;

        Assert.Equal(0d, progress.Percentage);
        Assert.Equal(0, progress.ProcessedBytes);
        Assert.Equal(0, progress.TotalBytes);
        Assert.Null(progress.SourceFilePath);
        Assert.Null(progress.DestinationFilePath);
    }

    [Fact]
    public void FileProcessProgress_Percentage_IsComputed()
    {
        var progress = new FileProcessProgress
        {
            SourceFilePath = "source",
            DestinationFilePath = "destination",
            TotalBytes = 200,
            ProcessedBytes = 50,
        };

        Assert.Equal(25d, progress.Percentage);
        Assert.Equal("source", progress.SourceFilePath);
        Assert.Equal("destination", progress.DestinationFilePath);

        progress.ProcessedBytes = 200;
        Assert.Equal(100d, progress.Percentage);

        progress.TotalBytes = 0;
        Assert.Equal(0d, progress.Percentage);
    }

    [Fact]
    public void DirectoryProcessProgress_Default_IsZeroPercent()
    {
        DirectoryProcessProgress progress = default;

        Assert.Equal(0d, progress.Percentage);
        Assert.Equal(0, progress.ProcessedBytes);
        Assert.Equal(0, progress.TotalBytes);
        Assert.Equal(0, progress.FileProcessedBytes);
        Assert.Equal(0, progress.FileTotalBytes);
        Assert.Null(progress.SourceDirPath);
        Assert.Null(progress.DestinationDirPath);
        Assert.Null(progress.SourceFilePath);
        Assert.Null(progress.DestinationFilePath);
    }

    [Fact]
    public void DirectoryProcessProgress_Percentage_IsComputed()
    {
        var progress = new DirectoryProcessProgress
        {
            SourceDirPath = "sourceDir",
            DestinationDirPath = "destinationDir",
            SourceFilePath = "sourceFile",
            DestinationFilePath = "destinationFile",
            TotalBytes = 400,
            ProcessedBytes = 100,
            FileTotalBytes = 50,
            FileProcessedBytes = 25,
        };

        Assert.Equal(25d, progress.Percentage);
        Assert.Equal("sourceDir", progress.SourceDirPath);
        Assert.Equal("destinationDir", progress.DestinationDirPath);
        Assert.Equal("sourceFile", progress.SourceFilePath);
        Assert.Equal("destinationFile", progress.DestinationFilePath);
        Assert.Equal(50, progress.FileTotalBytes);
        Assert.Equal(25, progress.FileProcessedBytes);

        progress.ProcessedBytes = 400;
        Assert.Equal(100d, progress.Percentage);

        progress.TotalBytes = 0;
        Assert.Equal(0d, progress.Percentage);
    }
}
