using System.Collections.ObjectModel;
using System.Globalization;
using Avalonia;
using FzLib.Avalonia.Converters;
using FzLib.Text;
using Xunit;

namespace FzLib.Avalonia.Tests.Converters;

public class StringListConverterTests
{
    private static object Convert(StringListConverter converter, object value, object parameter = null)
    {
        return converter.Convert(value, typeof(string), parameter, CultureInfo.InvariantCulture);
    }

    [Fact]
    public void Convert_Null_And_UnsetValue_Should_Return_Empty_String()
    {
        var converter = new StringListConverter();
        Assert.Equal("", Convert(converter, null));
        Assert.Equal("", Convert(converter, AvaloniaProperty.UnsetValue));
    }

    [Fact]
    public void Convert_String_Enumerable_Should_Join_With_DefaultSeparator()
    {
        var converter = new StringListConverter();
        Assert.Equal("a, b, c", Convert(converter, new[] { "a", "b", "c" }));
        Assert.Equal("a, b", Convert(converter, new List<string> { "a", "b" }));
        Assert.Equal("", Convert(converter, Array.Empty<string>()));
    }

    [Fact]
    public void Convert_EditableString_Enumerable_Should_Join_Values()
    {
        var converter = new StringListConverter();
        var list = new List<EditableString> { new("a"), new("b") };
        Assert.Equal("a, b", Convert(converter, list));

        var observable = new ObservableStringList(new[] { "x", "y" });
        Assert.Equal("x, y", Convert(converter, observable));
    }

    [Fact]
    public void Convert_Should_Use_Parameter_As_Separator()
    {
        var converter = new StringListConverter();
        Assert.Equal("a|b", Convert(converter, new[] { "a", "b" }, "|"));
        Assert.Equal("a, b", Convert(converter, new[] { "a", "b" }, 123));
        Assert.Equal("ab", Convert(converter, new[] { "a", "b" }, ""));
    }

    [Fact]
    public void Convert_Should_Use_DefaultSeparator_Property()
    {
        var converter = new StringListConverter { DefaultSeparator = " - " };
        Assert.Equal("a - b", Convert(converter, new[] { "a", "b" }));
        Assert.Equal("a|b", Convert(converter, new[] { "a", "b" }, "|"));
    }

    [Fact]
    public void Convert_With_Unsupported_Value_Should_Throw()
    {
        var converter = new StringListConverter();
        Assert.Throws<Exception>(() => converter.Convert(123, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.Throws<Exception>(() => converter.Convert(new List<object> { "a" }, typeof(string), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void ConvertBack_Should_Return_String_Array()
    {
        var converter = new StringListConverter();
        var result = Assert.IsType<string[]>(
            converter.ConvertBack("a, b，c", typeof(string[]), null, CultureInfo.InvariantCulture));
        Assert.Equal(new[] { "a", "b", "c" }, result);
    }

    [Fact]
    public void ConvertBack_Should_Return_List_And_ObservableCollection()
    {
        var converter = new StringListConverter();

        var list = Assert.IsType<List<string>>(
            converter.ConvertBack("a,b", typeof(List<string>), null, CultureInfo.InvariantCulture));
        Assert.Equal(new List<string> { "a", "b" }, list);

        var observable = Assert.IsType<ObservableCollection<string>>(
            converter.ConvertBack("a,b", typeof(ObservableCollection<string>), null, CultureInfo.InvariantCulture));
        Assert.Equal(new[] { "a", "b" }, observable);
    }

    [Fact]
    public void ConvertBack_Should_Trim_And_Remove_Empty_Entries()
    {
        var converter = new StringListConverter();
        var result = Assert.IsType<string[]>(
            converter.ConvertBack("  a , , b  ", typeof(string[]), null, CultureInfo.InvariantCulture));
        Assert.Equal(new[] { "a", "b" }, result);

        var empty = Assert.IsType<string[]>(
            converter.ConvertBack("", typeof(string[]), null, CultureInfo.InvariantCulture));
        Assert.Empty(empty);
    }

    [Fact]
    public void ConvertBack_With_Custom_Parameter_Should_Add_Separator()
    {
        var converter = new StringListConverter();
        var result = Assert.IsType<string[]>(
            converter.ConvertBack("a|b,c", typeof(string[]), "|", CultureInfo.InvariantCulture));
        Assert.Equal(new[] { "a", "b", "c" }, result);
    }

    [Fact]
    public void ConvertBack_With_Custom_DefaultSeparator_Should_Add_Separator()
    {
        var converter = new StringListConverter { DefaultSeparator = "|" };
        var result = Assert.IsType<string[]>(
            converter.ConvertBack("a|b", typeof(string[]), null, CultureInfo.InvariantCulture));
        Assert.Equal(new[] { "a", "b" }, result);
    }

    [Fact]
    public void ConvertBack_With_Custom_AcceptedSeparator_Should_Split()
    {
        var converter = new StringListConverter { AcceptedSeparator = [";"] };
        var result = Assert.IsType<string[]>(
            converter.ConvertBack("a;b;c", typeof(string[]), null, CultureInfo.InvariantCulture));
        Assert.Equal(new[] { "a", "b", "c" }, result);
    }

    [Fact]
    public void ConvertBack_With_EditableString_Should_Use_Value()
    {
        var converter = new StringListConverter();
        var result = Assert.IsType<string[]>(
            converter.ConvertBack(new EditableString("a,b"), typeof(string[]), null, CultureInfo.InvariantCulture));
        Assert.Equal(new[] { "a", "b" }, result);
    }

    [Fact]
    public void ConvertBack_With_Null_Should_Return_Empty_Collection()
    {
        var converter = new StringListConverter();
        var result = Assert.IsType<string[]>(
            converter.ConvertBack(null, typeof(string[]), null, CultureInfo.InvariantCulture));
        Assert.Empty(result);
    }

    [Fact]
    public void ConvertBack_With_Unsupported_Value_Should_Throw()
    {
        var converter = new StringListConverter();
        Assert.Throws<Exception>(() =>
            converter.ConvertBack(123, typeof(string[]), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void ConvertBack_With_Unsupported_TargetType_Should_Throw()
    {
        var converter = new StringListConverter();
        Assert.Throws<Exception>(() =>
            converter.ConvertBack("a,b", typeof(IEnumerable<string>), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Defaults_Should_Be_Comma_Space_And_Comma_Separators()
    {
        var converter = new StringListConverter();
        Assert.Equal(", ", converter.DefaultSeparator);
        Assert.Equal(new[] { ",", "，" }, converter.AcceptedSeparator);
    }
}
