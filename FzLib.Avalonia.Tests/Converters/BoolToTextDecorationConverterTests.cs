using System.Globalization;
using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using FzLib.Avalonia.Converters;
using Xunit;

namespace FzLib.Avalonia.Tests.Converters;

[Collection("AvaloniaConverters")]
public class BoolToTextDecorationConverterTests
{
    [AvaloniaFact]
    public void Convert_Should_Use_Underline_By_Default()
    {
        var converter = new BoolToTextDecorationConverter();
        var trueResult = Assert.IsType<TextDecorationCollection>(
            converter.Convert(true, typeof(TextDecorationCollection), null, CultureInfo.InvariantCulture));
        Assert.Same(TextDecorations.Underline, trueResult);

        var falseResult = Assert.IsType<TextDecorationCollection>(
            converter.Convert(false, typeof(TextDecorationCollection), null, CultureInfo.InvariantCulture));
        Assert.Empty(falseResult);
    }

    [AvaloniaFact]
    public void Custom_TrueTextDecoration_Should_Be_Used()
    {
        var converter = new BoolToTextDecorationConverter { TrueTextDecoration = TextDecorations.Strikethrough };
        var trueResult = Assert.IsType<TextDecorationCollection>(
            converter.Convert(true, typeof(TextDecorationCollection), null, CultureInfo.InvariantCulture));
        Assert.Same(TextDecorations.Strikethrough, trueResult);
    }

    [AvaloniaFact]
    public void Non_Boolean_Value_Should_Return_Empty_Collection()
    {
        var converter = new BoolToTextDecorationConverter();
        var result = Assert.IsType<TextDecorationCollection>(
            converter.Convert(null, typeof(TextDecorationCollection), null, CultureInfo.InvariantCulture));
        Assert.Empty(result);
    }
}
