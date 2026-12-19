using System.Globalization;
using FzLib.Avalonia.Converters;
using Xunit;

namespace FzLib.Avalonia.Tests.Converters;

public class CountToBoolConverterTests
{
    private static object Convert(CountToBoolConverter converter, object value)
    {
        return converter.Convert(value, typeof(bool), null, CultureInfo.InvariantCulture);
    }

    [Fact]
    public void Null_Should_Return_False()
    {
        var converter = new CountToBoolConverter
        {
            ComparisonValue = 0,
            Operator = ComparisonOperator.NotEqual
        };
        Assert.False((bool)Convert(converter, null));
    }

    [Theory]
    [InlineData(ComparisonOperator.GreaterThan, 3, 2, true)]
    [InlineData(ComparisonOperator.GreaterThan, 3, 3, false)]
    [InlineData(ComparisonOperator.LessThan, 1, 2, true)]
    [InlineData(ComparisonOperator.LessThan, 2, 2, false)]
    [InlineData(ComparisonOperator.GreaterThanOrEqual, 3, 3, true)]
    [InlineData(ComparisonOperator.GreaterThanOrEqual, 2, 3, false)]
    [InlineData(ComparisonOperator.LessThanOrEqual, 2, 2, true)]
    [InlineData(ComparisonOperator.LessThanOrEqual, 3, 2, false)]
    [InlineData(ComparisonOperator.Equal, 3, 3, true)]
    [InlineData(ComparisonOperator.Equal, 3, 2, false)]
    [InlineData(ComparisonOperator.NotEqual, 3, 2, true)]
    [InlineData(ComparisonOperator.NotEqual, 3, 3, false)]
    public void Convert_List_Should_Compare_Count(ComparisonOperator op, int count, int comparisonValue, bool expected)
    {
        var converter = new CountToBoolConverter
        {
            Operator = op,
            ComparisonValue = comparisonValue
        };
        var list = Enumerable.Range(0, count).ToList();
        Assert.Equal(expected, (bool)Convert(converter, list));
    }

    [Fact]
    public void Convert_Non_Collection_Enumerable_Should_Count_Elements()
    {
        var converter = new CountToBoolConverter
        {
            Operator = ComparisonOperator.Equal,
            ComparisonValue = 3
        };
        IEnumerable<int> range = Enumerable.Range(0, 3);
        Assert.False(range is System.Collections.ICollection);
        Assert.True((bool)Convert(converter, range));

        Assert.True((bool)Convert(converter, "abc"));
    }

    [Fact]
    public void Convert_Int_Should_Use_Value_As_Count()
    {
        var converter = new CountToBoolConverter
        {
            Operator = ComparisonOperator.GreaterThan,
            ComparisonValue = 0
        };
        Assert.True((bool)Convert(converter, 1));
        Assert.False((bool)Convert(converter, 0));
        Assert.False((bool)Convert(converter, -1));
    }

    [Fact]
    public void Convert_Unsupported_Value_Should_Throw_ArgumentException()
    {
        var converter = new CountToBoolConverter();
        Assert.Throws<ArgumentException>(() => converter.Convert(new object(), typeof(bool), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Unknown_Operator_Should_Throw_ArgumentOutOfRangeException()
    {
        var converter = new CountToBoolConverter { Operator = (ComparisonOperator)999 };
        Assert.Throws<ArgumentOutOfRangeException>(() => Convert(converter, new List<int>()));
    }

    [Fact]
    public void Defaults_Should_Be_Zero_And_GreaterThan()
    {
        var converter = new CountToBoolConverter();
        Assert.Equal(0, converter.ComparisonValue);
        Assert.Equal(ComparisonOperator.GreaterThan, converter.Operator);
    }

    [Fact]
    public void ConvertBack_Should_Throw_NotSupportedException()
    {
        var converter = new CountToBoolConverter();
        Assert.Throws<NotSupportedException>(() =>
            converter.ConvertBack(true, typeof(int), null, CultureInfo.InvariantCulture));
    }
}
