using System.Globalization;
using Avalonia;
using Avalonia.Media.Imaging;
using FzLib.Avalonia.Converters;
using Xunit;

namespace FzLib.Avalonia.Tests.Converters;

public class BitmapAssetValueConverterTests
{
    private const string OnePixelPngBase64 =
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=";

    private sealed class RecordingBitmapConverter : BitmapAssetValueConverter
    {
        public string LastPath { get; set; }

        public override Bitmap ConvertToBitmap(string filePath)
        {
            LastPath = filePath;
            return null;
        }
    }

    private sealed class ThrowingBitmapConverter : BitmapAssetValueConverter
    {
        public override Bitmap ConvertToBitmap(string filePath)
        {
            throw new InvalidOperationException("模拟解码失败");
        }
    }

    private static object Convert(BitmapAssetValueConverter converter, object value)
    {
        return converter.Convert(value, typeof(Bitmap), null, CultureInfo.InvariantCulture);
    }

    [Fact]
    public void Convert_Null_Should_Return_Null()
    {
        var converter = new BitmapAssetValueConverter();
        Assert.Null(Convert(converter, null));
    }

    [Fact]
    public void Convert_Non_String_Should_Return_Null_Or_Throw()
    {
        var converter = new BitmapAssetValueConverter();
        Assert.Null(Convert(converter, 123));

        converter.ReturnNullIfError = false;
        var exception = Assert.Throws<ArgumentException>(() => converter.Convert(123, typeof(Bitmap), null, CultureInfo.InvariantCulture));
        Assert.Contains(nameof(Int32), exception.Message);
    }

    [Fact]
    public void Convert_Missing_File_Should_Return_Null_Or_Throw()
    {
        var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".png");
        var converter = new BitmapAssetValueConverter();
        Assert.Null(Convert(converter, path));

        converter.ReturnNullIfError = false;
        Assert.Throws<FileNotFoundException>(() => converter.Convert(path, typeof(Bitmap), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Convert_Unsupported_Extension_Should_Return_Null_Or_Throw()
    {
        using var file = new TempFile(".txt");
        var converter = new BitmapAssetValueConverter();
        Assert.Null(Convert(converter, file.Path));

        converter.ReturnNullIfError = false;
        var exception = Assert.Throws<ArgumentException>(() => converter.Convert(file.Path, typeof(Bitmap), null, CultureInfo.InvariantCulture));
        Assert.Contains(".txt", exception.Message);
    }

    [Fact]
    public void Convert_Existing_Supported_File_Should_Call_ConvertToBitmap()
    {
        using var file = new TempFile(".png");
        var converter = new RecordingBitmapConverter();
        Assert.Null(Convert(converter, file.Path));
        Assert.Equal(new FileInfo(file.Path).FullName, converter.LastPath);
    }

    [Fact]
    public void Convert_Should_Be_Case_Insensitive_For_Extension()
    {
        using var file = new TempFile(".PNG");
        var converter = new RecordingBitmapConverter();
        Assert.Null(Convert(converter, file.Path));
        Assert.NotNull(converter.LastPath);
    }

    [Fact]
    public void Convert_Should_Use_Custom_SupportedExtensions()
    {
        using var custom = new TempFile(".custom");
        using var png = new TempFile(".png");
        var converter = new RecordingBitmapConverter { SupportedExtensions = [".custom"] };

        Assert.Null(Convert(converter, custom.Path));
        Assert.Equal(new FileInfo(custom.Path).FullName, converter.LastPath);

        converter.LastPath = null;
        Assert.Null(Convert(converter, png.Path));
        Assert.Null(converter.LastPath);

        converter.ReturnNullIfError = false;
        Assert.Throws<ArgumentException>(() => converter.Convert(png.Path, typeof(Bitmap), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Convert_When_ConvertToBitmap_Throws_Should_Return_Null_Or_Rethrow()
    {
        using var file = new TempFile(".png");
        var converter = new ThrowingBitmapConverter();

        Assert.Null(Convert(converter, file.Path));

        converter.ReturnNullIfError = false;
        var exception = Assert.Throws<InvalidOperationException>(
            () => converter.Convert(file.Path, typeof(Bitmap), null, CultureInfo.InvariantCulture));
        Assert.Contains("无法加载图片文件", exception.Message);
        Assert.NotNull(exception.InnerException);
        Assert.IsType<InvalidOperationException>(exception.InnerException);
    }

    [Fact(Skip = "当前 headless 平台未提供真实位图解码：空 PNG 文件也会返回 1x1 占位 Bitmap（未配置 Skia 渲染平台），无法在此验证真实图片解码，需启用 Skia 后运行")]
    public void Convert_Valid_Image_File_Should_Return_Decoded_Bitmap()
    {
        using var file = new TempFile(".png", System.Convert.FromBase64String(OnePixelPngBase64));
        var converter = new BitmapAssetValueConverter { ReturnNullIfError = false };
        var bitmap = Assert.IsType<Bitmap>(
            converter.Convert(file.Path, typeof(Bitmap), null, CultureInfo.InvariantCulture));
        Assert.Equal(new PixelSize(1, 1), bitmap.PixelSize);
    }

    [Fact]
    public void Convert_Empty_Path_Should_Return_Null_When_ReturnNullIfError_Is_True()
    {
        var converter = new BitmapAssetValueConverter();
        Assert.Null(Convert(converter, ""));
        Assert.Null(Convert(converter, " "));
        Assert.Null(Convert(converter, "\0"));
    }

    [Fact]
    public void ConvertBack_Should_Throw_NotSupportedException()
    {
        var converter = new BitmapAssetValueConverter();
        Assert.Throws<NotSupportedException>(() =>
            converter.ConvertBack(null, typeof(string), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Defaults_Should_Contain_Common_Image_Extensions()
    {
        var converter = new BitmapAssetValueConverter();
        Assert.True(converter.ReturnNullIfError);
        Assert.Contains(".png", converter.SupportedExtensions);
        Assert.Contains(".jpg", converter.SupportedExtensions);
        Assert.Contains(".jpeg", converter.SupportedExtensions);
        Assert.Contains(".gif", converter.SupportedExtensions);
        Assert.Contains(".bmp", converter.SupportedExtensions);
        Assert.Contains(".tiff", converter.SupportedExtensions);
        Assert.Contains(".tif", converter.SupportedExtensions);
    }
}
