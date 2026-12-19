using System.Text;
using FzLib.Text;
using Xunit;

namespace FzLib.Tests.Text;

public class EncodingDetectorTests
{
    [Fact]
    public void DetectFromBytes_WithNull_Should_ReturnNull()
    {
        Assert.Null(EncodingDetector.DetectFromBytes(null));
    }

    [Fact]
    public void DetectFromBytes_WithEmptyArray_Should_ReturnNull()
    {
        Assert.Null(EncodingDetector.DetectFromBytes(Array.Empty<byte>()));
    }

    [Fact]
    public void DetectFromBytes_WithUtf8Bom_Should_ReturnUtf8()
    {
        var bytes = new byte[] { 0xEF, 0xBB, 0xBF, 0x61, 0x62, 0x63 };
        Assert.Equal(Encoding.UTF8, EncodingDetector.DetectFromBytes(bytes));
    }

    [Fact]
    public void DetectFromBytes_WithUtf16LittleEndianBom_Should_ReturnUnicode()
    {
        var bytes = new byte[] { 0xFF, 0xFE, 0x61, 0x00 };
        Assert.Equal(Encoding.Unicode, EncodingDetector.DetectFromBytes(bytes));
    }

    [Fact]
    public void DetectFromBytes_WithUtf16BigEndianBom_Should_ReturnBigEndianUnicode()
    {
        var bytes = new byte[] { 0xFE, 0xFF, 0x00, 0x61 };
        Assert.Equal(Encoding.BigEndianUnicode, EncodingDetector.DetectFromBytes(bytes));
    }

    [Fact]
    public void DetectFromBytes_WithAscii_Should_ReturnUtf8()
    {
        Assert.Equal(Encoding.UTF8, EncodingDetector.DetectFromBytes(Encoding.ASCII.GetBytes("hello")));
    }

    [Fact]
    public void DetectFromBytes_WithTwoBytes_Should_ReturnUtf8()
    {
        Assert.Equal(Encoding.UTF8, EncodingDetector.DetectFromBytes(new byte[] { 0x61, 0x62 }));
    }

    [Fact]
    public void DetectFromBytes_WithUtf8WithoutBom_Should_ReturnUtf8()
    {
        // 前 4 字节内完整包含一个多字节字符，使 IsLikelyUtf8 判定通过
        Assert.Equal(Encoding.UTF8, EncodingDetector.DetectFromBytes(Encoding.UTF8.GetBytes("a你好")));
    }

    [Fact]
    public void DetectFromBytes_WithUtf8MultiByteSequenceCutAtBufferEnd_Should_ReturnUtf8CodePage()
    {
        var detected = EncodingDetector.DetectFromBytes(Encoding.UTF8.GetBytes("你好"));
        Assert.Equal(Encoding.UTF8.CodePage, detected.CodePage);
    }

    [Fact]
    public void DetectFromFile_WithBomFile_Should_ReturnUtf8()
    {
        using var directory = new TempDirectory();
        string path = Path.Combine(directory.Path, "utf8.txt");
        File.WriteAllBytes(path, new byte[] { 0xEF, 0xBB, 0xBF, 0x61, 0x62 });

        Assert.Equal(Encoding.UTF8, EncodingDetector.DetectFromFile(path));
    }

    [Fact]
    public void DetectFromFile_WithUtf16File_Should_ReturnUnicode()
    {
        using var directory = new TempDirectory();
        string path = Path.Combine(directory.Path, "utf16.txt");
        File.WriteAllText(path, "hello", Encoding.Unicode);

        Assert.Equal(Encoding.Unicode, EncodingDetector.DetectFromFile(path));
    }

    [Fact]
    public void DetectFromFile_WithMissingFile_Should_ThrowFileNotFoundException()
    {
        using var directory = new TempDirectory();
        string path = Path.Combine(directory.Path, "missing.txt");

        var exception = Assert.Throws<FileNotFoundException>(() => EncodingDetector.DetectFromFile(path));
        Assert.Equal(path, exception.FileName);
    }

    [Fact]
    public void DetectFromStream_WithNull_Should_ThrowArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => EncodingDetector.DetectFromStream(null));
    }

    [Fact]
    public void DetectFromStream_WithNonReadableStream_Should_ThrowArgumentException()
    {
        Assert.Throws<ArgumentException>(() => EncodingDetector.DetectFromStream(new NonReadableStream()));
    }

    [Fact]
    public void DetectFromStream_Should_ReadFromCurrentPosition()
    {
        using var stream = new MemoryStream(new byte[] { 0x00, 0x00, 0xFF, 0xFE, 0x61, 0x00 });
        stream.Position = 2;

        Assert.Equal(Encoding.Unicode, EncodingDetector.DetectFromStream(stream));
    }

    [Fact]
    public void DetectFromBytes_WithNonUtf8WithoutBom_Should_NotReturnUtf8()
    {
        // Latin-1 编码的 "café"，其中 0xE9 不是合法的 UTF-8 序列
        byte[] latin1 = { 0x63, 0x61, 0x66, 0xE9 };
        Assert.NotEqual(Encoding.UTF8, EncodingDetector.DetectFromBytes(latin1));
    }

    [Fact]
    public void DetectFromStream_Should_NotConsumeStreamPosition()
    {
        using var stream = new MemoryStream(new byte[] { 0xEF, 0xBB, 0xBF, 0x61 });
        long originalPosition = stream.Position;

        EncodingDetector.DetectFromStream(stream);

        Assert.Equal(originalPosition, stream.Position);
    }

    [Fact]
    public void DetectFromStream_WithShortReads_Should_DetectBom()
    {
        using var stream = new ShortReadStream(new byte[] { 0xFF, 0xFE, 0x61, 0x00 }, 1);
        Assert.Equal(Encoding.Unicode, EncodingDetector.DetectFromStream(stream));
    }

    [Fact]
    public void DetectFromStream_WithEmptyStream_Should_ReturnNull()
    {
        using var stream = new MemoryStream();
        Assert.Null(EncodingDetector.DetectFromStream(stream));
    }

    [Fact]
    public void DetectFromBytes_WithUtf32LittleEndianBom_Should_ReturnUtf32()
    {
        var bytes = new byte[] { 0xFF, 0xFE, 0x00, 0x00, 0x61, 0x00, 0x00, 0x00 };
        Assert.Equal(Encoding.UTF32, EncodingDetector.DetectFromBytes(bytes));
    }

    private sealed class TempDirectory : IDisposable
    {
        public TempDirectory()
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "FzLibTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path);
        }

        public string Path { get; }

        public void Dispose()
        {
            try
            {
                Directory.Delete(Path, true);
            }
            catch
            {
            }
        }
    }

    private sealed class NonReadableStream : Stream
    {
        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => 0;
        public override long Position { get => 0; set => throw new NotSupportedException(); }

        public override void Flush()
        {
        }

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    private sealed class ShortReadStream : Stream
    {
        private readonly byte[] data;
        private readonly int maxBytesPerRead;
        private int position;

        public ShortReadStream(byte[] data, int maxBytesPerRead)
        {
            this.data = data;
            this.maxBytesPerRead = maxBytesPerRead;
        }

        public override bool CanRead => true;
        public override bool CanSeek => true;
        public override bool CanWrite => false;
        public override long Length => data.Length;

        public override long Position
        {
            get => position;
            set => position = (int)value;
        }

        public override void Flush()
        {
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            int countToRead = Math.Min(Math.Min(count, maxBytesPerRead), data.Length - position);
            if (countToRead <= 0)
            {
                return 0;
            }

            Array.Copy(data, position, buffer, offset, countToRead);
            position += countToRead;
            return countToRead;
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
