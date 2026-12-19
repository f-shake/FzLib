using System.Collections.ObjectModel;
using System.Globalization;
using Avalonia;
using FzLib.Avalonia.Converters;
using Xunit;

namespace FzLib.Avalonia.Tests.Converters;

public class BoolLogicConverterTests
{
    private static bool ConvertBool(BoolLogicConverter converter, params object[] values)
    {
        return (bool)converter.Convert(values, typeof(bool), null, CultureInfo.InvariantCulture);
    }

    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, false)]
    public void And_Should_Return_Conjunction(bool a, bool b, bool expected)
    {
        var converter = new BoolLogicConverter { Operator = BoolLogicConverter.LogicalOperator.And };
        Assert.Equal(expected, ConvertBool(converter, a, b));
    }

    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    [InlineData(false, false, false)]
    public void Or_Should_Return_Disjunction(bool a, bool b, bool expected)
    {
        var converter = new BoolLogicConverter { Operator = BoolLogicConverter.LogicalOperator.Or };
        Assert.Equal(expected, ConvertBool(converter, a, b));
    }

    [Theory]
    [InlineData(true, true, false)]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    [InlineData(false, false, false)]
    public void Xor_Should_Return_Exclusive_Or(bool a, bool b, bool expected)
    {
        var converter = new BoolLogicConverter { Operator = BoolLogicConverter.LogicalOperator.Xor };
        Assert.Equal(expected, ConvertBool(converter, a, b));
    }

    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, true)]
    public void Xnor_With_Two_Inputs_Should_Return_Negated_Xor(bool a, bool b, bool expected)
    {
        var converter = new BoolLogicConverter { Operator = BoolLogicConverter.LogicalOperator.Xnor };
        Assert.Equal(expected, ConvertBool(converter, a, b));
    }

    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, false)]
    public void And_With_Three_Inputs_Should_Return_Conjunction(bool a, bool b, bool expected)
    {
        var converter = new BoolLogicConverter { Operator = BoolLogicConverter.LogicalOperator.And };
        Assert.Equal(expected, ConvertBool(converter, a, b, true));
    }

    [Fact]
    public void And_With_Single_Input_Should_Return_That_Input()
    {
        var converter = new BoolLogicConverter { Operator = BoolLogicConverter.LogicalOperator.And };
        Assert.True(ConvertBool(converter, true));
        Assert.False(ConvertBool(converter, false));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void Nor_With_Single_Input_Should_Negate_It(bool value, bool expected)
    {
        var converter = new BoolLogicConverter { Operator = BoolLogicConverter.LogicalOperator.Nor };
        Assert.Equal(expected, ConvertBool(converter, value));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void Nand_With_Single_Input_Should_Negate_It(bool value, bool expected)
    {
        var converter = new BoolLogicConverter { Operator = BoolLogicConverter.LogicalOperator.Nand };
        Assert.Equal(expected, ConvertBool(converter, value));
    }

    [Fact]
    public void Nor_With_Two_Inputs_Should_Return_Negated_Or()
    {
        var converter = new BoolLogicConverter { Operator = BoolLogicConverter.LogicalOperator.Nor };
        Assert.True(ConvertBool(converter, false, false));
        Assert.False(ConvertBool(converter, false, true));
        Assert.False(ConvertBool(converter, true, true));
    }

    [Fact]
    public void Nand_With_Two_Inputs_Should_Return_Negated_And()
    {
        var converter = new BoolLogicConverter { Operator = BoolLogicConverter.LogicalOperator.Nand };
        Assert.True(ConvertBool(converter, false, false));
        Assert.True(ConvertBool(converter, true, false));
        Assert.False(ConvertBool(converter, true, true));
    }

    [Fact]
    public void Nor_With_Three_Inputs_Should_Return_Negated_Or()
    {
        var converter = new BoolLogicConverter { Operator = BoolLogicConverter.LogicalOperator.Nor };
        Assert.False(ConvertBool(converter, false, false, true));
        Assert.True(ConvertBool(converter, false, false, false));
    }

    [Fact]
    public void Nand_With_Three_Inputs_Should_Return_Negated_And()
    {
        var converter = new BoolLogicConverter { Operator = BoolLogicConverter.LogicalOperator.Nand };
        Assert.True(ConvertBool(converter, true, true, false));
        Assert.False(ConvertBool(converter, true, true, true));
    }

    [Fact]
    public void Xnor_With_Three_Inputs_Should_Return_Negated_Xor()
    {
        var converter = new BoolLogicConverter { Operator = BoolLogicConverter.LogicalOperator.Xnor };
        // true ^ false ^ false = true，异或后再取反应为 false。
        Assert.False(ConvertBool(converter, true, false, false));
    }

    [Fact]
    public void Values_Null_Or_Empty_Should_Return_False()
    {
        var converter = new BoolLogicConverter();
        Assert.False((bool)converter.Convert(null, typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.False((bool)converter.Convert(Array.Empty<object>(), typeof(bool), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Non_Boolean_Value_Should_Throw_ArgumentException()
    {
        var converter = new BoolLogicConverter();
        Assert.Throws<ArgumentException>(() => converter.Convert(new object[] { true, "true" }, typeof(bool), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Unknown_Operator_Should_Throw_ArgumentOutOfRangeException()
    {
        var converter = new BoolLogicConverter { Operator = (BoolLogicConverter.LogicalOperator)999 };
        Assert.Throws<ArgumentOutOfRangeException>(() => ConvertBool(converter, true, false));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ReturnTrue_Should_Return_True_When_Null_Or_Unset(bool useUnsetValue)
    {
        var converter = new BoolLogicConverter
        {
            Operator = BoolLogicConverter.LogicalOperator.And,
            NullOrUnsetBehavior = BoolLogicConverter.NullOrUnsetHandling.ReturnTrue
        };
        object missing = useUnsetValue ? AvaloniaProperty.UnsetValue : null;
        Assert.True(ConvertBool(converter, false, missing));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ReturnFalse_Should_Return_False_When_Null_Or_Unset(bool useUnsetValue)
    {
        var converter = new BoolLogicConverter
        {
            Operator = BoolLogicConverter.LogicalOperator.Or,
            NullOrUnsetBehavior = BoolLogicConverter.NullOrUnsetHandling.ReturnFalse
        };
        object missing = useUnsetValue ? AvaloniaProperty.UnsetValue : null;
        Assert.False(ConvertBool(converter, true, missing));
    }

    [Fact]
    public void ThrowException_Should_Throw_When_Null()
    {
        var converter = new BoolLogicConverter
        {
            NullOrUnsetBehavior = BoolLogicConverter.NullOrUnsetHandling.ThrowException
        };
        Assert.Throws<ArgumentException>(() => converter.Convert(new object[] { true, null }, typeof(bool), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void SeenAsTrue_With_Writable_Values_Should_Treat_Null_As_True()
    {
        var converter = new BoolLogicConverter
        {
            Operator = BoolLogicConverter.LogicalOperator.And,
            NullOrUnsetBehavior = BoolLogicConverter.NullOrUnsetHandling.SeenAsTrue
        };
        Assert.True(ConvertBool(converter, true, null));
        Assert.True(ConvertBool(converter, true, AvaloniaProperty.UnsetValue));

        converter.Operator = BoolLogicConverter.LogicalOperator.Or;
        Assert.True(ConvertBool(converter, false, null));
    }

    [Fact]
    public void SeenAsFalse_With_Writable_Values_Should_Treat_Null_As_False()
    {
        var converter = new BoolLogicConverter
        {
            Operator = BoolLogicConverter.LogicalOperator.And,
            NullOrUnsetBehavior = BoolLogicConverter.NullOrUnsetHandling.SeenAsFalse
        };
        Assert.False(ConvertBool(converter, true, null));
        Assert.False(ConvertBool(converter, true, AvaloniaProperty.UnsetValue));
    }

    [Fact]
    public void Unknown_Null_Handling_Should_Throw_ArgumentOutOfRangeException()
    {
        var converter = new BoolLogicConverter
        {
            NullOrUnsetBehavior = (BoolLogicConverter.NullOrUnsetHandling)999
        };
        Assert.Throws<ArgumentOutOfRangeException>(() => converter.Convert(new object[] { true, null }, typeof(bool), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void SeenAsTrue_With_ReadOnly_Values_Should_Not_Throw()
    {
        var converter = new BoolLogicConverter
        {
            Operator = BoolLogicConverter.LogicalOperator.And,
            NullOrUnsetBehavior = BoolLogicConverter.NullOrUnsetHandling.SeenAsTrue
        };
        var values = new ReadOnlyCollection<object>(new object[] { true, null });
        Assert.True((bool)converter.Convert(values, typeof(bool), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void SeenAsFalse_With_ReadOnly_Values_Should_Not_Throw()
    {
        var converter = new BoolLogicConverter
        {
            Operator = BoolLogicConverter.LogicalOperator.And,
            NullOrUnsetBehavior = BoolLogicConverter.NullOrUnsetHandling.SeenAsFalse
        };
        var values = new ReadOnlyCollection<object>(new object[] { true, null });
        Assert.False((bool)converter.Convert(values, typeof(bool), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Defaults_Should_Be_And_And_ReturnFalse()
    {
        var converter = new BoolLogicConverter();
        Assert.Equal(BoolLogicConverter.LogicalOperator.And, converter.Operator);
        Assert.Equal(BoolLogicConverter.NullOrUnsetHandling.ReturnFalse, converter.NullOrUnsetBehavior);
    }

    [Fact]
    public void ConvertBack_Should_Throw_NotImplementedException()
    {
        var converter = new BoolLogicConverter();
        Assert.Throws<NotImplementedException>(() =>
            converter.ConvertBack(true, new[] { typeof(bool), typeof(bool) }, null, CultureInfo.InvariantCulture));
    }
}
