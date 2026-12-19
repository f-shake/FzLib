using System.Globalization;
using Avalonia;
using Avalonia.Layout;
using FzLib.Avalonia.Converters;
using Xunit;

namespace FzLib.Avalonia.Tests.Converters;

public class NumberToAlignmentConverterTests
{
    private static object Convert(NumberToAlignmentConverter converter, object value, Type targetType)
    {
        return converter.Convert(value, targetType, null, CultureInfo.InvariantCulture);
    }

    [Theory]
    [InlineData(0, HorizontalAlignment.Stretch)]
    [InlineData(1, HorizontalAlignment.Left)]
    [InlineData(2, HorizontalAlignment.Center)]
    [InlineData(3, HorizontalAlignment.Right)]
    public void Convert_To_HorizontalAlignment(int value, HorizontalAlignment expected)
    {
        var converter = new NumberToAlignmentConverter();
        Assert.Equal(expected, Assert.IsType<HorizontalAlignment>(Convert(converter, value, typeof(HorizontalAlignment))));
    }

    [Theory]
    [InlineData(0, VerticalAlignment.Stretch)]
    [InlineData(1, VerticalAlignment.Top)]
    [InlineData(2, VerticalAlignment.Center)]
    [InlineData(3, VerticalAlignment.Bottom)]
    public void Convert_To_VerticalAlignment(int value, VerticalAlignment expected)
    {
        var converter = new NumberToAlignmentConverter();
        Assert.Equal(expected, Assert.IsType<VerticalAlignment>(Convert(converter, value, typeof(VerticalAlignment))));
    }

    [Fact]
    public void Convert_Should_Accept_Convertible_Values_And_Null_As_Zero()
    {
        var converter = new NumberToAlignmentConverter();
        Assert.Equal(HorizontalAlignment.Center, Convert(converter, "2", typeof(HorizontalAlignment)));
        Assert.Equal(HorizontalAlignment.Left, Convert(converter, 1.4d, typeof(HorizontalAlignment)));
        Assert.Equal(HorizontalAlignment.Stretch, Convert(converter, null, typeof(HorizontalAlignment)));
    }

    [Fact]
    public void Convert_With_Out_Of_Range_Value_Should_Throw()
    {
        var converter = new NumberToAlignmentConverter();
        Assert.Throws<ArgumentOutOfRangeException>(() => Convert(converter, 4, typeof(HorizontalAlignment)));
        Assert.Throws<ArgumentOutOfRangeException>(() => Convert(converter, -1, typeof(VerticalAlignment)));
    }

    [Fact]
    public void Convert_With_Unsupported_TargetType_Should_Throw()
    {
        var converter = new NumberToAlignmentConverter();
        Assert.Throws<ArgumentException>(() => Convert(converter, 1, typeof(string)));
        Assert.Throws<ArgumentException>(() => Convert(converter, 1, null));
    }

    [Fact]
    public void ConvertBack_Should_Map_Alignments_To_Numbers()
    {
        var converter = new NumberToAlignmentConverter();
        Assert.Equal(0, converter.ConvertBack(HorizontalAlignment.Stretch, typeof(int), null, CultureInfo.InvariantCulture));
        Assert.Equal(1, converter.ConvertBack(HorizontalAlignment.Left, typeof(int), null, CultureInfo.InvariantCulture));
        Assert.Equal(2, converter.ConvertBack(HorizontalAlignment.Center, typeof(int), null, CultureInfo.InvariantCulture));
        Assert.Equal(3, converter.ConvertBack(HorizontalAlignment.Right, typeof(int), null, CultureInfo.InvariantCulture));
        Assert.Equal(0, converter.ConvertBack(VerticalAlignment.Stretch, typeof(int), null, CultureInfo.InvariantCulture));
        Assert.Equal(1, converter.ConvertBack(VerticalAlignment.Top, typeof(int), null, CultureInfo.InvariantCulture));
        Assert.Equal(2, converter.ConvertBack(VerticalAlignment.Center, typeof(int), null, CultureInfo.InvariantCulture));
        Assert.Equal(3, converter.ConvertBack(VerticalAlignment.Bottom, typeof(int), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void ConvertBack_With_Null_Should_Return_Zero()
    {
        var converter = new NumberToAlignmentConverter();
        Assert.Equal(0, converter.ConvertBack(null, typeof(int), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void ConvertBack_With_Unknown_Enum_Value_Should_Return_Zero()
    {
        var converter = new NumberToAlignmentConverter();
        Assert.Equal(0, converter.ConvertBack((HorizontalAlignment)99, typeof(int), null, CultureInfo.InvariantCulture));
        Assert.Equal(0, converter.ConvertBack((VerticalAlignment)99, typeof(int), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void ConvertBack_With_Unsupported_Value_Should_Throw()
    {
        var converter = new NumberToAlignmentConverter();
        Assert.Throws<ArgumentException>(() => converter.ConvertBack("Left", typeof(int), null, CultureInfo.InvariantCulture));
    }
}

public class NumberToThicknessConverterTests
{
    private static object Convert(NumberToThicknessConverter converter, object value)
    {
        return converter.Convert(value, typeof(Thickness), null, CultureInfo.InvariantCulture);
    }

    [Fact]
    public void Convert_Should_Create_Uniform_Thickness()
    {
        var converter = new NumberToThicknessConverter();
        Assert.Equal(new Thickness(5), Assert.IsType<Thickness>(Convert(converter, 5)));
        Assert.Equal(new Thickness(2.5), Assert.IsType<Thickness>(Convert(converter, 2.5d)));
        Assert.Equal(new Thickness(3), Assert.IsType<Thickness>(Convert(converter, "3")));
    }

    [Fact]
    public void Convert_With_Null_Should_Return_Zero_Thickness()
    {
        var converter = new NumberToThicknessConverter();
        Assert.Equal(new Thickness(0), Assert.IsType<Thickness>(Convert(converter, null)));
    }

    [Fact]
    public void ConvertBack_Should_Return_Uniform_Value()
    {
        var converter = new NumberToThicknessConverter();
        var result = Assert.IsType<double>(
            converter.ConvertBack(new Thickness(4), typeof(double), null, CultureInfo.InvariantCulture));
        Assert.Equal(4d, result);
    }

    [Fact]
    public void ConvertBack_With_NonUniform_Thickness_Should_Throw()
    {
        var converter = new NumberToThicknessConverter();
        Assert.Throws<ArgumentException>(() =>
            converter.ConvertBack(new Thickness(1, 2, 1, 1), typeof(double), null, CultureInfo.InvariantCulture));
        Assert.Throws<ArgumentException>(() =>
            converter.ConvertBack(new Thickness(1, 1, 2, 1), typeof(double), null, CultureInfo.InvariantCulture));
        Assert.Throws<ArgumentException>(() =>
            converter.ConvertBack(new Thickness(1, 1, 1, 2), typeof(double), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void ConvertBack_With_Unsupported_Value_Should_Throw()
    {
        var converter = new NumberToThicknessConverter();
        Assert.Throws<ArgumentException>(() =>
            converter.ConvertBack(5, typeof(double), null, CultureInfo.InvariantCulture));
        Assert.Throws<ArgumentException>(() =>
            converter.ConvertBack(null, typeof(double), null, CultureInfo.InvariantCulture));
    }
}
