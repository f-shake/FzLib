using System.Globalization;
using FzLib.Avalonia.Converters;
using Xunit;

namespace FzLib.Avalonia.Tests.Converters;

public class DataSizeConverterTests
{
    private static DataSizeConverter CreateConverter(int decimalDigits = 2)
    {
        return new DataSizeConverter([" B", " KB", " MB", " GB", " TB"]) { DecimalDigits = decimalDigits };
    }

    private static object Convert(DataSizeConverter converter, object value)
    {
        return converter.Convert(value, typeof(string), null, CultureInfo.InvariantCulture);
    }

    [Fact]
    public void Defaults_Should_Be_Two_Decimal_Digits()
    {
        var converter = CreateConverter();
        Assert.Equal(2, converter.DecimalDigits);
        Assert.Equal(new[] { " B", " KB", " MB", " GB", " TB" }, converter.Units);
    }

    [Fact]
    public void Convert_Null_Should_Return_Null()
    {
        Assert.Null(Convert(CreateConverter(), null));
    }

    [Fact]
    public void Convert_Non_Convertible_Should_Return_Null()
    {
        Assert.Null(Convert(CreateConverter(), new object()));
    }

    [Fact]
    public void Convert_Size_Under_One_Unit_Should_Use_Whole_Number()
    {
        using var _ = new CultureScope("");
        var converter = CreateConverter();
        Assert.Equal("1 B", Convert(converter, 1));
        Assert.Equal("1023 B", Convert(converter, 1023));
        Assert.Equal("1023 B", Convert(converter, 1023.4d));
    }

    [Theory]
    [InlineData(1024d, "1.00 KB")]
    [InlineData(1536d, "1.50 KB")]
    [InlineData(1048576d, "1.00 MB")]
    [InlineData(1073741824d, "1.00 GB")]
    [InlineData(1099511627776d, "1.00 TB")]
    public void Convert_Should_Scale_By_1024(double value, string expected)
    {
        using var _ = new CultureScope("");
        Assert.Equal(expected, Convert(CreateConverter(), value));
    }

    [Fact]
    public void Convert_Should_Support_DecimalDigits()
    {
        using var _ = new CultureScope("");
        Assert.Equal("2 KB", Convert(CreateConverter(0), 2048));
        Assert.Equal("1.500 KB", Convert(CreateConverter(3), 1536));
        Assert.Equal("1.5000 KB", Convert(CreateConverter(4), 1536));
    }

    [Fact]
    public void Convert_Negative_Size_Should_Return_Empty_String()
    {
        Assert.Equal("", Convert(CreateConverter(), -1));
        Assert.Equal("", Convert(CreateConverter(), -1d));
    }

    [Fact]
    public void Convert_With_Null_Or_Empty_Units_Should_Return_Empty_String()
    {
        Assert.Equal("", Convert(new DataSizeConverter(null), 1024));
        Assert.Equal("", Convert(new DataSizeConverter(Array.Empty<string>()), 1024));
    }

    [Fact]
    public void Convert_With_Ignored_Leading_Units_Should_Skip_Units()
    {
        using var _ = new CultureScope("");
        var converter = new DataSizeConverter([null, null, " Mbps"]);
        Assert.Equal("1.00 Mbps", Convert(converter, 1048576));
        Assert.Equal("0.00 Mbps", Convert(converter, 1024));

        var kbps = new DataSizeConverter([null, " Kbps"]);
        Assert.Equal("1.00 Kbps", Convert(kbps, 1024));
        Assert.Equal("0.00 Kbps", Convert(kbps, 1));
    }

    [Fact]
    public void Convert_With_Single_Unit_Should_Not_Scale()
    {
        using var _ = new CultureScope("");
        var converter = new DataSizeConverter([" B"]);
        Assert.Equal("2048 B", Convert(converter, 2048));
    }

    [Fact]
    public void Convert_String_And_Boolean_Should_Be_Convertible()
    {
        using var _ = new CultureScope("");
        var converter = CreateConverter();
        Assert.Equal("1.00 KB", Convert(converter, "1024"));
        Assert.Equal("1 B", Convert(converter, true));
        Assert.Equal("0 B", Convert(converter, false));
    }

    [Fact]
    public void Convert_Should_Format_Using_Current_Culture()
    {
        using (new CultureScope("de-DE"))
        {
            Assert.Equal("1,50 KB", Convert(CreateConverter(), 1536));
        }

        using (new CultureScope(""))
        {
            Assert.Equal("1.50 KB", Convert(CreateConverter(), 1536));
        }
    }

    [Fact]
    public void ConvertBack_Should_Throw_NotImplementedException()
    {
        var converter = CreateConverter();
        Assert.Throws<NotImplementedException>(() =>
            converter.ConvertBack("1 KB", typeof(long), null, CultureInfo.InvariantCulture));
    }
}
