using System.Globalization;
using FzLib.Avalonia.Converters;
using Xunit;

namespace FzLib.Avalonia.Tests.Converters;

public class ValueMappingConverterTests
{
    private static object Convert(ValueMappingConverter converter, object value)
    {
        return converter.Convert(value, typeof(string), null, CultureInfo.InvariantCulture);
    }

    [Fact]
    public void Convert_Null_Should_Return_Null_Even_Without_Map()
    {
        var converter = new ValueMappingConverter();
        Assert.Null(Convert(converter, null));
    }

    [Fact]
    public void Convert_Without_Map_Should_Throw_NullReferenceException()
    {
        var converter = new ValueMappingConverter();
        Assert.Throws<NullReferenceException>(() => Convert(converter, 1));
    }

    [Fact]
    public void Convert_Should_Return_Mapped_Value()
    {
        var converter = new ValueMappingConverter
        {
            Map = new Dictionary<string, string>
            {
                ["1"] = "One",
                ["two"] = "Two"
            }
        };
        Assert.Equal("One", Convert(converter, 1));
        Assert.Equal("One", Convert(converter, "1"));
        Assert.Equal("Two", Convert(converter, "two"));
    }

    [Fact]
    public void Convert_With_Missing_Key_Should_Return_Key_By_Default()
    {
        var converter = new ValueMappingConverter
        {
            Map = new Dictionary<string, string> { ["1"] = "One" }
        };
        Assert.Equal("3", Convert(converter, 3));
        Assert.Equal("missing", Convert(converter, "missing"));
    }

    [Fact]
    public void Convert_With_Missing_Key_Should_Throw_When_Configured()
    {
        var converter = new ValueMappingConverter
        {
            Map = new Dictionary<string, string> { ["1"] = "One" },
            ThrowIfNotInMap = true
        };
        var exception = Assert.Throws<KeyNotFoundException>(() => Convert(converter, 3));
        Assert.Contains("3", exception.Message);
    }

    [Fact]
    public void GetString_Should_Be_Overridable()
    {
        var converter = new LowercaseMappingConverter
        {
            Map = new Dictionary<string, string> { ["abc"] = "Mapped" }
        };
        Assert.Equal("Mapped", Convert(converter, "ABC"));
    }

    [Fact]
    public void ConvertBack_Should_Throw_NotSupportedException()
    {
        var converter = new ValueMappingConverter();
        Assert.Throws<NotSupportedException>(() =>
            converter.ConvertBack("One", typeof(int), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Defaults_Should_Not_Throw_On_Missing_Key()
    {
        var converter = new ValueMappingConverter();
        Assert.False(converter.ThrowIfNotInMap);
        Assert.Null(converter.Map);
    }

    private sealed class LowercaseMappingConverter : ValueMappingConverter
    {
        public override string GetString(object obj)
        {
            return obj.ToString().ToLowerInvariant();
        }
    }
}
