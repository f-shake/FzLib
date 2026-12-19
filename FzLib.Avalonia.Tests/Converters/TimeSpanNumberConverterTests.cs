using System.Globalization;
using Avalonia.Data;
using FzLib.Avalonia.Converters;
using Xunit;

namespace FzLib.Avalonia.Tests.Converters;

public class TimeSpanNumberConverterTests
{
    private static object Convert(TimeSpanNumberConverter converter, object value, object parameter)
    {
        return converter.Convert(value, typeof(decimal), parameter, CultureInfo.InvariantCulture);
    }

    private static object ConvertBack(TimeSpanNumberConverter converter, object value, object parameter)
    {
        return converter.ConvertBack(value, typeof(TimeSpan), parameter, CultureInfo.InvariantCulture);
    }

    [Fact]
    public void Convert_Should_Return_Total_Hours_Minutes_Seconds()
    {
        var converter = new TimeSpanNumberConverter();
        var time = new TimeSpan(1, 30, 0);
        Assert.Equal(1.5m, Assert.IsType<decimal>(Convert(converter, time, "h")));
        Assert.Equal(90m, Assert.IsType<decimal>(Convert(converter, time, "m")));
        Assert.Equal(5400m, Assert.IsType<decimal>(Convert(converter, time, "s")));
    }

    [Fact]
    public void Convert_With_Non_TimeSpan_Should_Return_Null()
    {
        var converter = new TimeSpanNumberConverter();
        Assert.Null(Convert(converter, null, "h"));
        Assert.Null(Convert(converter, "01:00:00", "h"));
        Assert.Null(Convert(converter, 123, "invalid"));
    }

    [Theory]
    [InlineData("H")]
    [InlineData("")]
    [InlineData(null)]
    public void Convert_With_Unknown_Parameter_Should_Throw(string parameter)
    {
        var converter = new TimeSpanNumberConverter();
        Assert.Throws<NotSupportedException>(() => Convert(converter, TimeSpan.FromHours(1), parameter));
    }

    [Fact]
    public void ConvertBack_Should_Create_TimeSpan_From_Number()
    {
        using var _ = new CultureScope("");
        var converter = new TimeSpanNumberConverter();
        Assert.Equal(TimeSpan.FromHours(2.5), ConvertBack(converter, "2.5", "h"));
        Assert.Equal(TimeSpan.FromMinutes(90), ConvertBack(converter, 90, "m"));
        Assert.Equal(TimeSpan.FromSeconds(45), ConvertBack(converter, 45d, "s"));
        Assert.Equal(TimeSpan.FromHours(2), ConvertBack(converter, 2, "h"));
    }

    [Fact]
    public void ConvertBack_With_Null_Value_Should_Return_Zero()
    {
        var converter = new TimeSpanNumberConverter();
        Assert.Equal(TimeSpan.Zero, ConvertBack(converter, null, "s"));
    }

    [Fact]
    public void ConvertBack_With_Unknown_Parameter_Should_Throw()
    {
        var converter = new TimeSpanNumberConverter();
        Assert.Throws<NotSupportedException>(() => ConvertBack(converter, 1, "H"));
        Assert.Throws<NotSupportedException>(() => ConvertBack(converter, 1, null));
    }

    [Fact]
    public void ConvertBack_With_Invalid_Value_Should_Return_BindingNotification()
    {
        var converter = new TimeSpanNumberConverter();
        using var _ = new CultureScope("");
        var result = ConvertBack(converter, "abc", "h");
        var notification = Assert.IsType<BindingNotification>(result);
        Assert.Equal(BindingErrorType.Error, notification.ErrorType);
        Assert.IsType<InvalidOperationException>(notification.Error);
    }

    [Fact]
    public void ConvertBack_With_Object_Should_Return_BindingNotification()
    {
        var converter = new TimeSpanNumberConverter();
        var result = ConvertBack(converter, new object(), "h");
        Assert.IsType<BindingNotification>(result);
    }

    [Fact]
    public void ConvertBack_Should_Respect_Current_Culture()
    {
        var converter = new TimeSpanNumberConverter();

        using (new CultureScope("de-DE"))
        {
            Assert.Equal(TimeSpan.FromMinutes(1.5), ConvertBack(converter, "1,5", "m"));
        }

        using (new CultureScope(""))
        {
            // 不变量区域性把逗号当作千分位分隔符，"1,5" 解析为 15。
            Assert.Equal(TimeSpan.FromMinutes(15), ConvertBack(converter, "1,5", "m"));
        }
    }
}
