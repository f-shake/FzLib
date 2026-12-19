using FzLib.Avalonia.MarkupExtensions;
using Xunit;

namespace FzLib.Avalonia.Tests.MarkupExtensions;

public class StringToDictionaryExtensionTests
{
    private static Dictionary<string, string> Provide(StringToDictionaryExtension extension)
    {
        return Assert.IsType<Dictionary<string, string>>(extension.ProvideValue(null));
    }

    [Fact]
    public void Constructor_With_KeyValuePairs_Should_Parse_Dictionary()
    {
        var result = Provide(new StringToDictionaryExtension("a:1;b:2;c:3"));
        Assert.Equal(3, result.Count);
        Assert.Equal("1", result["a"]);
        Assert.Equal("2", result["b"]);
        Assert.Equal("3", result["c"]);
    }

    [Fact]
    public void Property_KeyValuePairs_Should_Parse_Dictionary()
    {
        var extension = new StringToDictionaryExtension { KeyValuePairs = "a:1;b:2" };
        var result = Provide(extension);
        Assert.Equal("1", result["a"]);
        Assert.Equal("2", result["b"]);
    }

    [Fact]
    public void Empty_Null_Or_Whitespace_Should_Return_Empty_Dictionary()
    {
        Assert.Empty(Provide(new StringToDictionaryExtension()));
        Assert.Empty(Provide(new StringToDictionaryExtension((string)null)));
        Assert.Empty(Provide(new StringToDictionaryExtension("")));
        Assert.Empty(Provide(new StringToDictionaryExtension("   ")));
    }

    [Fact]
    public void Keys_And_Values_Should_Be_Trimmed()
    {
        var result = Provide(new StringToDictionaryExtension(" a : 1 ; b : 2 "));
        Assert.Equal("1", result["a"]);
        Assert.Equal("2", result["b"]);
    }

    [Fact]
    public void Empty_Pairs_Should_Be_Ignored_And_Last_Duplicate_Wins()
    {
        var result = Provide(new StringToDictionaryExtension(";;a:1;;b:2;a:3;;"));
        Assert.Equal(2, result.Count);
        Assert.Equal("3", result["a"]);
        Assert.Equal("2", result["b"]);
    }

    [Fact]
    public void Pairs_Without_Separator_Should_Be_Ignored()
    {
        var result = Provide(new StringToDictionaryExtension("a:1;invalid;b:2"));
        Assert.Equal(2, result.Count);
        Assert.False(result.ContainsKey("invalid"));
    }

    [Fact]
    public void Value_Containing_KeyValueSeparator_Should_Keep_Remaining_Part()
    {
        var result = Provide(new StringToDictionaryExtension("url:http://example.com/a:b"));
        Assert.Equal("http://example.com/a:b", result["url"]);
    }

    [Fact]
    public void Empty_Value_Should_Be_Allowed()
    {
        var result = Provide(new StringToDictionaryExtension("a:"));
        Assert.Equal("", result["a"]);
    }

    [Fact]
    public void Custom_Separators_Should_Be_Used()
    {
        var extension = new StringToDictionaryExtension("a=1,b=2")
        {
            KeyValueSeparator = '=',
            PairSeparator = ','
        };
        var result = Provide(extension);
        Assert.Equal("1", result["a"]);
        Assert.Equal("2", result["b"]);
    }

    [Fact]
    public void Defaults_Should_Be_Colon_And_Semicolon()
    {
        var extension = new StringToDictionaryExtension();
        Assert.Equal(':', extension.KeyValueSeparator);
        Assert.Equal(';', extension.PairSeparator);
        Assert.Null(extension.KeyValuePairs);
    }
}
