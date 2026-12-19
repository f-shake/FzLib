using System.Globalization;
using Avalonia.Data;
using FzLib.Avalonia.Converters;
using Xunit;

namespace FzLib.Avalonia.Tests.Converters;

public class TimeSpanConverterTests
{
    private static object ConvertBack(TimeSpanConverter converter, object value)
    {
        return converter.ConvertBack(value, typeof(TimeSpan), null, CultureInfo.InvariantCulture);
    }

    [Fact]
    public void Convert_Null_Should_Return_Null()
    {
        var converter = new TimeSpanConverter();
        Assert.Null(converter.Convert(null, typeof(string), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Convert_Should_Use_Default_Format()
    {
        var converter = new TimeSpanConverter();
        Assert.Equal("hh\\:mm\\:ss", converter.Format);
        Assert.Equal("01:02:03", converter.Convert(new TimeSpan(1, 2, 3), typeof(string), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Convert_Should_Use_Custom_Format()
    {
        var converter = new TimeSpanConverter { Format = "mm\\:ss" };
        Assert.Equal("02:03", converter.Convert(new TimeSpan(1, 2, 3), typeof(string), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Convert_With_Non_TimeSpan_Should_Throw()
    {
        var converter = new TimeSpanConverter();
        Assert.Throws<Exception>(() => converter.Convert("01:02:03", typeof(string), null, CultureInfo.InvariantCulture));
        Assert.Throws<Exception>(() => converter.Convert(123, typeof(string), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void ConvertBack_Null_Should_Return_Null()
    {
        var converter = new TimeSpanConverter();
        Assert.Null(ConvertBack(converter, null));
    }

    [Fact]
    public void ConvertBack_Should_Parse_Clock_Format()
    {
        var converter = new TimeSpanConverter();
        Assert.Equal(new TimeSpan(12, 34, 56), ConvertBack(converter, "12:34:56"));
        Assert.Equal(new TimeSpan(1, 2, 3), ConvertBack(converter, " 01:02:03 "));
    }

    [Fact]
    public void ConvertBack_Should_Normalize_Semicolons_And_FullWidth_Colons()
    {
        var converter = new TimeSpanConverter();
        Assert.Equal(new TimeSpan(12, 34, 56), ConvertBack(converter, "12;34;56"));
        Assert.Equal(new TimeSpan(12, 34, 56), ConvertBack(converter, "12：34：56"));
        Assert.Equal(new TimeSpan(12, 34, 56), ConvertBack(converter, "12；34；56"));
    }

    [Fact]
    public void ConvertBack_With_One_Colon_Should_Prepend_Zero_Hour()
    {
        var converter = new TimeSpanConverter();
        Assert.Equal(new TimeSpan(0, 1, 2), ConvertBack(converter, "01:02"));
    }

    [Fact]
    public void ConvertBack_Seconds_Should_Support_Decimal_And_Case_Insensitive_Suffix()
    {
        using var _ = new CultureScope("");
        var converter = new TimeSpanConverter();
        Assert.Equal(TimeSpan.FromSeconds(12), ConvertBack(converter, "12s"));
        Assert.Equal(TimeSpan.FromSeconds(12), ConvertBack(converter, "12S"));
        Assert.Equal(TimeSpan.FromSeconds(1.5), ConvertBack(converter, "1.5s"));
    }

    [Fact]
    public void ConvertBack_Minutes_Should_Support_Decimal_Suffix()
    {
        using var _ = new CultureScope("");
        var converter = new TimeSpanConverter();
        Assert.Equal(TimeSpan.FromMinutes(34), ConvertBack(converter, "34m"));
        Assert.Equal(TimeSpan.FromMinutes(1.5), ConvertBack(converter, "1.5m"));
    }

    [Fact]
    public void ConvertBack_Hours_Should_Support_Decimal_Suffix()
    {
        using var _ = new CultureScope("");
        var converter = new TimeSpanConverter();
        Assert.Equal(TimeSpan.FromHours(2), ConvertBack(converter, "2h"));
        Assert.Equal(TimeSpan.FromMinutes(30), ConvertBack(converter, "0.5h"));
    }

    [Fact]
    public void ConvertBack_Should_Support_Custom_Format()
    {
        using var _ = new CultureScope("");
        var converter = new TimeSpanConverter { Format = "hh\\-mm\\-ss" };
        Assert.Equal("01-02-03", converter.Convert(new TimeSpan(1, 2, 3), typeof(string), null, CultureInfo.InvariantCulture));
        Assert.Equal(new TimeSpan(1, 2, 3), ConvertBack(converter, "01-02-03"));
    }

    [Fact]
    public void ConvertBack_Invalid_String_Should_Return_BindingNotification()
    {
        using var _ = new CultureScope("");
        var converter = new TimeSpanConverter();
        var result = ConvertBack(converter, "abc");
        var notification = Assert.IsType<BindingNotification>(result);
        Assert.Equal(BindingErrorType.Error, notification.ErrorType);
        Assert.IsType<InvalidOperationException>(notification.Error);
    }

    [Fact]
    public void ConvertBack_With_Non_String_Should_Throw()
    {
        var converter = new TimeSpanConverter();
        Assert.Throws<Exception>(() => ConvertBack(converter, 123));
        Assert.Throws<Exception>(() => ConvertBack(converter, TimeSpan.Zero));
    }

    [Fact]
    public void ConvertBack_Should_Respect_Current_Culture()
    {
        var converter = new TimeSpanConverter();

        using (new CultureScope("de-DE"))
        {
            Assert.Equal(TimeSpan.FromSeconds(1.5), ConvertBack(converter, "1,5s"));
        }

        using (new CultureScope(""))
        {
            // 不变量区域性把逗号当作千分位分隔符，"1,5s" 解析为 15 秒。
            Assert.Equal(TimeSpan.FromSeconds(15), ConvertBack(converter, "1,5s"));
        }
    }
}
