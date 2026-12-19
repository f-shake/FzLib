using System.Globalization;
using FzLib.Avalonia.Converters;
using Xunit;

namespace FzLib.Avalonia.Tests.Converters;

public class ValueToBoolConverterTests
{
    private enum SampleEnum
    {
        Zero = 0,
        One = 1,
        Two = 2
    }

    private enum OtherEnum
    {
        Zero = 0,
        One = 1,
        Two = 2
    }

    private static object Convert(EnumToBoolConverter converter, object value)
    {
        return converter.Convert(value, typeof(bool), null, CultureInfo.InvariantCulture);
    }

    [Fact]
    public void EnumToBool_Should_Return_True_When_Value_Is_In_TrueValues()
    {
        var converter = new EnumToBoolConverter
        {
            TrueValues = [SampleEnum.Zero, SampleEnum.Two]
        };
        Assert.True((bool)Convert(converter, SampleEnum.Zero));
        Assert.False((bool)Convert(converter, SampleEnum.One));
        Assert.True((bool)Convert(converter, SampleEnum.Two));
    }

    [Fact]
    public void EnumToBool_With_Empty_Or_Null_TrueValues_Should_Return_False()
    {
        var converter = new EnumToBoolConverter();
        Assert.False((bool)Convert(converter, SampleEnum.Zero));
        converter.TrueValues = null;
        Assert.False((bool)Convert(converter, SampleEnum.Zero));

        converter.InverseResult = true;
        Assert.True((bool)Convert(converter, SampleEnum.Zero));
    }

    [Fact]
    public void EnumToBool_Should_Not_Match_Other_Enum_Type_With_Same_Numeric_Value()
    {
        var converter = new EnumToBoolConverter
        {
            TrueValues = [SampleEnum.One]
        };
        Assert.False((bool)Convert(converter, OtherEnum.One));
    }

    [Fact]
    public void EnumToBool_With_Non_Enum_Value_Should_Throw_ArgumentException()
    {
        var converter = new EnumToBoolConverter();
        Assert.Throws<ArgumentException>(() => converter.Convert("Zero", typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.Throws<ArgumentException>(() => converter.Convert(1, typeof(bool), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Null_Should_Use_NullValue_And_InverseResult()
    {
        var converter = new EnumToBoolConverter();
        Assert.False((bool)Convert(converter, null));

        converter.NullValue = true;
        Assert.True((bool)Convert(converter, null));

        converter.InverseResult = true;
        Assert.False((bool)Convert(converter, null));

        converter.NullValue = false;
        Assert.True((bool)Convert(converter, null));
    }

    [Fact]
    public void ThrowIfNull_Should_Throw_For_Null()
    {
        var converter = new EnumToBoolConverter { ThrowIfNull = true };
        Assert.Throws<ArgumentNullException>(() =>
            converter.Convert(null, typeof(bool), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void InverseResult_Should_Invert_ConvertImpl_Result()
    {
        var converter = new EnumToBoolConverter
        {
            TrueValues = [SampleEnum.One],
            InverseResult = true
        };
        Assert.False((bool)Convert(converter, SampleEnum.One));
        Assert.True((bool)Convert(converter, SampleEnum.Zero));
    }

    [Fact]
    public void ValueToBool_ConvertBack_Should_Throw_NotImplementedException()
    {
        var converter = new EnumToBoolConverter();
        Assert.Throws<NotImplementedException>(() =>
            converter.ConvertBack(true, typeof(SampleEnum), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Defaults_Should_Be_NotThrowing_With_False_Result()
    {
        var converter = new EnumToBoolConverter();
        Assert.False(converter.ThrowIfNull);
        Assert.False(converter.NullValue);
        Assert.False(converter.InverseResult);
    }

    private static object Convert(EqualToBoolConverter converter, object value, object parameter = null)
    {
        return converter.Convert(value, typeof(bool), parameter, CultureInfo.InvariantCulture);
    }

    [Fact]
    public void EqualToBool_Should_Compare_With_ComparisionValue()
    {
        var converter = new EqualToBoolConverter { ComparisionValue = "abc" };
        Assert.True((bool)Convert(converter, "abc"));
        Assert.True((bool)Convert(converter, "ABC"));
        Assert.False((bool)Convert(converter, "abd"));
    }

    [Fact]
    public void EqualToBool_Should_Fall_Back_To_String_Representation()
    {
        var converter = new EqualToBoolConverter { ComparisionValue = "5" };
        Assert.True((bool)Convert(converter, 5));

        converter.ComparisionValue = 5;
        Assert.True((bool)Convert(converter, "5"));
    }

    [Fact]
    public void EqualToBool_Should_Use_Parameter_When_ComparisionValue_Is_Null()
    {
        var converter = new EqualToBoolConverter();
        Assert.True((bool)Convert(converter, "abc", "ABC"));
        Assert.False((bool)Convert(converter, "abc", "abd"));
        Assert.True((bool)Convert(converter, 5, "5"));
        Assert.False((bool)Convert(converter, "abc", null));
    }

    [Fact]
    public void EqualToBool_Should_Prefer_ComparisionValue_Over_Parameter()
    {
        var converter = new EqualToBoolConverter { ComparisionValue = "expected" };
        Assert.True((bool)Convert(converter, "expected", "parameter"));
        Assert.False((bool)Convert(converter, "parameter", "parameter"));
    }

    [Fact]
    public void EqualToBool_StringComparison_Should_Be_Configurable()
    {
        var converter = new EqualToBoolConverter
        {
            ComparisionValue = "abc",
            StringComparison = StringComparison.Ordinal
        };
        Assert.True((bool)Convert(converter, "abc"));
        Assert.False((bool)Convert(converter, "ABC"));
    }

    [Fact]
    public void EqualToBool_Default_StringComparison_Should_Ignore_Case()
    {
        var converter = new EqualToBoolConverter { ComparisionValue = "abc" };
        Assert.Equal(StringComparison.OrdinalIgnoreCase, converter.StringComparison);
        Assert.True((bool)Convert(converter, "ABC"));
    }

    [Fact]
    public void EqualToBool_CompareType_Should_Check_Type_Of_ComparisionValue()
    {
        var converter = new EqualToBoolConverter { ComparisionValue = typeof(string) };
        Assert.True(converter.CompareType);
        Assert.True((bool)Convert(converter, "abc"));
        Assert.False((bool)Convert(converter, 5));
    }

    [Fact]
    public void EqualToBool_CompareType_Should_Check_Type_Of_Parameter()
    {
        var converter = new EqualToBoolConverter();
        Assert.True((bool)Convert(converter, "abc", typeof(string)));
        Assert.False((bool)Convert(converter, 5, typeof(string)));
        Assert.True((bool)Convert(converter, 5, typeof(int)));
    }

    [Fact]
    public void EqualToBool_CompareType_With_Interface_Should_Use_IsInstanceOfType()
    {
        var converter = new EqualToBoolConverter { ComparisionValue = typeof(IComparable) };
        Assert.True((bool)Convert(converter, "abc"));
        Assert.True((bool)Convert(converter, 5));
        Assert.False((bool)Convert(converter, new object()));
    }

    [Fact]
    public void EqualToBool_CompareType_False_Should_Not_Use_IsInstanceOfType()
    {
        var converter = new EqualToBoolConverter
        {
            ComparisionValue = typeof(string),
            CompareType = false
        };
        Assert.False((bool)Convert(converter, "abc"));
        Assert.True((bool)Convert(converter, typeof(string)));
    }

    [Fact]
    public void EqualToBool_With_Null_Value_Should_Use_NullValue()
    {
        var converter = new EqualToBoolConverter { ComparisionValue = null, NullValue = true };
        Assert.True((bool)Convert(converter, null, "anything"));
    }

    [Fact]
    public void EqualToBool_With_No_Comparison_Should_Only_Match_Nothing()
    {
        var converter = new EqualToBoolConverter();
        Assert.False((bool)Convert(converter, "abc"));
        Assert.False((bool)Convert(converter, 5));
        Assert.False((bool)Convert(converter, "abc", 5));
    }
}
