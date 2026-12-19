using System.Globalization;
using System.Reflection;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Data.Converters;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using FzLib.Avalonia.Converters;
using Xunit;
using Presets = FzLib.Avalonia.Converters.Converters;

namespace FzLib.Avalonia.Tests.Converters;

[Collection("AvaloniaConverters")]
public class InternalConvertersTests
{
    private static IMultiValueConverter CreateConverter()
    {
        var type = typeof(Presets).Assembly.GetType("FzLib.Avalonia.Converters.BorderGapMaskConverter", throwOnError: true);
        return (IMultiValueConverter)Activator.CreateInstance(type, nonPublic: true);
    }

    [Fact]
    public void BorderGapMask_Should_Exist_In_InternalConverters()
    {
        var type = typeof(Presets).Assembly.GetType("FzLib.Avalonia.Converters.InternalConverters", throwOnError: true);
        var field = type.GetField("BorderGapMask", BindingFlags.Public | BindingFlags.Static);
        Assert.NotNull(field);
        var converter = field.GetValue(null);
        Assert.NotNull(converter);
        Assert.IsAssignableFrom<IMultiValueConverter>(converter);
    }

    [AvaloniaFact]
    public void Convert_Should_Create_VisualBrush_With_Expected_Grid()
    {
        var converter = CreateConverter();
        var result = converter.Convert(
            new object[] { 10d, 20d, 100d, 50d },
            typeof(VisualBrush),
            "6",
            CultureInfo.InvariantCulture);

        var brush = Assert.IsType<VisualBrush>(result);
        var grid = Assert.IsType<Grid>(brush.Visual);
        Assert.Equal(100d, grid.Width);
        Assert.Equal(50d, grid.Height);

        Assert.Equal(3, grid.ColumnDefinitions.Count);
        Assert.Equal(new GridLength(6, GridUnitType.Pixel), grid.ColumnDefinitions[0].Width);
        Assert.Equal(new GridLength(10, GridUnitType.Pixel), grid.ColumnDefinitions[1].Width);
        Assert.Equal(new GridLength(1, GridUnitType.Star), grid.ColumnDefinitions[2].Width);

        Assert.Equal(2, grid.RowDefinitions.Count);
        Assert.Equal(new GridLength(10, GridUnitType.Pixel), grid.RowDefinitions[0].Height);
        Assert.Equal(new GridLength(1, GridUnitType.Star), grid.RowDefinitions[1].Height);

        var rectangles = grid.Children.OfType<Rectangle>().ToList();
        Assert.Equal(3, rectangles.Count);
        Assert.Equal(2, Grid.GetRowSpan(rectangles[0]));
        Assert.Equal(1, Grid.GetColumn(rectangles[1]));
        Assert.Equal(1, Grid.GetRow(rectangles[1]));
        Assert.Equal(2, Grid.GetColumn(rectangles[2]));
        Assert.Equal(2, Grid.GetRowSpan(rectangles[2]));
        Assert.All(rectangles, rectangle => Assert.Same(Brushes.Black, rectangle.Fill));
    }

    [Fact]
    public void Convert_Should_Use_ConverterParameter_For_First_Column_Width()
    {
        var converter = CreateConverter();
        var result = converter.Convert(
            new object[] { 10d, 20d, 100d, 50d },
            typeof(VisualBrush),
            "6",
            CultureInfo.InvariantCulture);
        var grid = Assert.IsType<Grid>(Assert.IsType<VisualBrush>(result).Visual);
        Assert.Equal(6d, grid.ColumnDefinitions[0].Width.Value);
    }
}
