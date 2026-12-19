using System.Globalization;
using Avalonia.Media;
using FzLib.Avalonia.Converters;
using Xunit;

namespace FzLib.Avalonia.Tests.Converters;

public class BoolToIntegerConverterTests
{
    private static object Convert(BoolToIntegerConverter converter, object value)
    {
        return converter.Convert(value, typeof(int), null, CultureInfo.InvariantCulture);
    }

    [Fact]
    public void Defaults_Should_Map_True_To_One_And_False_To_Zero()
    {
        var converter = new BoolToIntegerConverter();
        Assert.Equal(1, converter.TrueNumber);
        Assert.Equal(0, converter.FalseNumber);
        Assert.Equal(1, Assert.IsType<int>(Convert(converter, true)));
        Assert.Equal(0, Assert.IsType<int>(Convert(converter, false)));
    }

    [Fact]
    public void Custom_Numbers_Should_Be_Used()
    {
        var converter = new BoolToIntegerConverter { TrueNumber = 10, FalseNumber = -5 };
        Assert.Equal(10, Assert.IsType<int>(Convert(converter, true)));
        Assert.Equal(-5, Assert.IsType<int>(Convert(converter, false)));
    }

    [Fact]
    public void Non_Boolean_Values_Should_Map_To_FalseNumber()
    {
        var converter = new BoolToIntegerConverter { TrueNumber = 1, FalseNumber = 9 };
        Assert.Equal(9, Assert.IsType<int>(Convert(converter, "true")));
        Assert.Equal(9, Assert.IsType<int>(Convert(converter, null)));
        Assert.Equal(9, Assert.IsType<int>(Convert(converter, 1)));
    }

    [Fact]
    public void ConvertBack_Should_Map_Known_Numbers()
    {
        var converter = new BoolToIntegerConverter { TrueNumber = 10, FalseNumber = -5 };
        Assert.True((bool)converter.ConvertBack(10, typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.False((bool)converter.ConvertBack(-5, typeof(bool), null, CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData(2)]
    [InlineData("1")]
    [InlineData(null)]
    public void ConvertBack_With_Unknown_Value_Should_Throw_ArgumentOutOfRangeException(object value)
    {
        var converter = new BoolToIntegerConverter();
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            converter.ConvertBack(value, typeof(bool), null, CultureInfo.InvariantCulture));
    }
}

public class BoolToStringConverterTests
{
    private static object Convert(BoolToStringConverter converter, object value)
    {
        return converter.Convert(value, typeof(string), null, CultureInfo.InvariantCulture);
    }

    [Fact]
    public void Convert_Should_Return_TrueString_And_FalseString()
    {
        var converter = new BoolToStringConverter { TrueString = "是", FalseString = "否" };
        Assert.Equal("是", Convert(converter, true));
        Assert.Equal("否", Convert(converter, false));
    }

    [Fact]
    public void Default_Strings_Should_Be_Null_And_NonBoolean_Should_Use_FalseString()
    {
        var converter = new BoolToStringConverter();
        Assert.Null(converter.TrueString);
        Assert.Null(converter.FalseString);
        Assert.Null(Convert(converter, true));
        Assert.Null(Convert(converter, false));
        Assert.Null(Convert(converter, "true"));
    }

    [Fact]
    public void ConvertBack_Should_Throw_NotImplementedException()
    {
        var converter = new BoolToStringConverter { TrueString = "true", FalseString = "false" };
        Assert.Throws<NotImplementedException>(() =>
            converter.ConvertBack("true", typeof(bool), null, CultureInfo.InvariantCulture));
    }
}

public class InverseBoolConverterTests
{
    [Fact]
    public void Convert_Should_Invert()
    {
        var converter = new InverseBoolConverter();
        Assert.False((bool)converter.Convert(true, typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.True((bool)converter.Convert(false, typeof(bool), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Non_Boolean_Values_Should_Be_Treated_As_False()
    {
        var converter = new InverseBoolConverter();
        Assert.True((bool)converter.Convert(null, typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.True((bool)converter.Convert("true", typeof(bool), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void ConvertBack_Should_Throw_NotImplementedException()
    {
        var converter = new InverseBoolConverter();
        Assert.Throws<NotImplementedException>(() =>
            converter.ConvertBack(false, typeof(bool), null, CultureInfo.InvariantCulture));
    }
}

public class BoolToFontStyleConverterTests
{
    [Fact]
    public void Convert_Should_Use_Italic_By_Default()
    {
        var converter = new BoolToFontStyleConverter();
        Assert.Equal(FontStyle.Italic, converter.Convert(true, typeof(FontStyle), null, CultureInfo.InvariantCulture));
        Assert.Equal(FontStyle.Normal, converter.Convert(false, typeof(FontStyle), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Custom_TrueFontStyle_Should_Be_Used()
    {
        var converter = new BoolToFontStyleConverter { TrueFontStyle = FontStyle.Oblique };
        Assert.Equal(FontStyle.Oblique, converter.Convert(true, typeof(FontStyle), null, CultureInfo.InvariantCulture));
        Assert.Equal(FontStyle.Normal, converter.Convert(false, typeof(FontStyle), null, CultureInfo.InvariantCulture));
    }
}

public class BoolToFontWeightConverterTests
{
    [Fact]
    public void Convert_Should_Use_Bold_By_Default()
    {
        var converter = new BoolToFontWeightConverter();
        Assert.Equal(FontWeight.Bold, converter.Convert(true, typeof(FontWeight), null, CultureInfo.InvariantCulture));
        Assert.Equal(FontWeight.Normal, converter.Convert(false, typeof(FontWeight), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Custom_TrueFontWeight_Should_Be_Used()
    {
        var converter = new BoolToFontWeightConverter { TrueFontWeight = FontWeight.Light };
        Assert.Equal(FontWeight.Light, converter.Convert(true, typeof(FontWeight), null, CultureInfo.InvariantCulture));
        Assert.Equal(FontWeight.Normal, converter.Convert(false, typeof(FontWeight), null, CultureInfo.InvariantCulture));
    }
}

public class BoolToOpacityStyleConverterTests
{
    [Fact]
    public void Convert_Should_Return_One_And_Zero()
    {
        var converter = new BoolToOpacityStyleConverter();
        Assert.Equal(1d, converter.Convert(true, typeof(double), null, CultureInfo.InvariantCulture));
        Assert.Equal(0d, converter.Convert(false, typeof(double), null, CultureInfo.InvariantCulture));
        Assert.Equal(0d, converter.Convert("true", typeof(double), null, CultureInfo.InvariantCulture));
    }
}

public class BoolToTextWrappingConverterTests
{
    [Fact]
    public void Convert_Should_Use_Wrap_By_Default()
    {
        var converter = new BoolToTextWrappingConverter();
        Assert.Equal(TextWrapping.Wrap, converter.Convert(true, typeof(TextWrapping), null, CultureInfo.InvariantCulture));
        Assert.Equal(TextWrapping.NoWrap, converter.Convert(false, typeof(TextWrapping), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Custom_TrueTextWrapping_Should_Be_Used()
    {
        var converter = new BoolToTextWrappingConverter { TrueTextWrapping = TextWrapping.WrapWithOverflow };
        Assert.Equal(TextWrapping.WrapWithOverflow, converter.Convert(true, typeof(TextWrapping), null, CultureInfo.InvariantCulture));
        Assert.Equal(TextWrapping.NoWrap, converter.Convert(false, typeof(TextWrapping), null, CultureInfo.InvariantCulture));
    }
}
