using System.Globalization;
using FzLib.Avalonia.Converters;
using Xunit;

namespace FzLib.Avalonia.Tests.Converters;

public class NullToBoolConverterTests
{
    private static object Convert(NullToBoolConverter converter, object value)
    {
        return converter.Convert(value, typeof(bool), null, CultureInfo.InvariantCulture);
    }

    [Fact]
    public void Defaults_Should_Be_False_When_Null_And_Treat_Empty_String_As_Null()
    {
        var converter = new NullToBoolConverter();
        Assert.False(converter.ValueWhenNull);
        Assert.True(converter.AsNullIfStringWhiteSpace);
    }

    [Fact]
    public void Null_Should_Return_ValueWhenNull()
    {
        var converter = new NullToBoolConverter();
        Assert.False((bool)Convert(converter, null));

        converter.ValueWhenNull = true;
        Assert.True((bool)Convert(converter, null));
    }

    [Fact]
    public void Empty_String_Should_Be_Treated_As_Null()
    {
        var converter = new NullToBoolConverter();
        Assert.False((bool)Convert(converter, ""));

        converter.ValueWhenNull = true;
        Assert.True((bool)Convert(converter, ""));
    }

    [Fact]
    public void Whitespace_String_Should_Not_Be_Treated_As_Null()
    {
        var converter = new NullToBoolConverter();
        Assert.True((bool)Convert(converter, " "));

        converter.ValueWhenNull = true;
        Assert.False((bool)Convert(converter, " "));
    }

    [Fact]
    public void Empty_String_Should_Be_Value_When_AsNullIfStringWhiteSpace_Is_False()
    {
        var converter = new NullToBoolConverter { AsNullIfStringWhiteSpace = false };
        Assert.True((bool)Convert(converter, ""));

        converter.ValueWhenNull = true;
        Assert.False((bool)Convert(converter, ""));
    }

    [Theory]
    [InlineData("value")]
    [InlineData("0")]
    [InlineData(0)]
    [InlineData(false)]
    public void Non_Null_Value_Should_Return_Negated_ValueWhenNull(object value)
    {
        var converter = new NullToBoolConverter();
        Assert.True((bool)Convert(converter, value));

        converter.ValueWhenNull = true;
        Assert.False((bool)Convert(converter, value));
    }

    [Fact]
    public void ConvertBack_Should_Throw_NotImplementedException()
    {
        var converter = new NullToBoolConverter();
        Assert.Throws<NotImplementedException>(() =>
            converter.ConvertBack(true, typeof(object), null, CultureInfo.InvariantCulture));
    }
}
