using FzLib.Text;
using Xunit;

namespace FzLib.Tests.Text;

public class StringExtensionTests
{
    [Theory]
    [InlineData("abc.txt", ".txt", "abc")]
    [InlineData("abc.txt", "txt", "abc.")]
    [InlineData("abc", "abc", "")]
    [InlineData("aaa", "aa", "a")]
    [InlineData("abc.txt", ".TXT", "abc.txt")]
    [InlineData("abc", ".txt", "abc")]
    [InlineData("", "x", "")]
    [InlineData("abc.txt", "", "abc.txt")]
    [InlineData("abc.txt", null, "abc.txt")]
    [InlineData(null, ".txt", null)]
    public void RemoveEnd_Should_RemoveSuffixOnlyWhenMatched(string input, string suffix, string expected)
    {
        Assert.Equal(expected, input.RemoveEnd(suffix));
    }

    [Theory]
    [InlineData("prefix_body", "prefix_", "body")]
    [InlineData("abc", "abc", "")]
    [InlineData("abc", "x", "abc")]
    [InlineData("abc", "abcd", "abc")]
    [InlineData("abc", "", "abc")]
    [InlineData("abc", null, "abc")]
    [InlineData(null, "a", null)]
    [InlineData("ABC", "abc", "ABC")]
    public void RemoveStart_Should_RemovePrefixOnlyWhenMatched(string input, string prefix, string expected)
    {
        Assert.Equal(expected, input.RemoveStart(prefix));
    }

    [Fact]
    public void SplitLines_Should_SplitOnAllLineBreakStyles()
    {
        Assert.Equal(new[] { "a", "b", "c", "d" }, "a\r\nb\nc\rd".SplitLines());
    }

    [Fact]
    public void SplitLines_Should_RemoveEmptyLinesByDefault()
    {
        Assert.Equal(new[] { "a", "b" }, "a\n\nb\n".SplitLines());
        Assert.Equal(new[] { "a", "b" }, "\r\n\na\r\n\r\nb".SplitLines());
    }

    [Fact]
    public void SplitLines_WithRemoveEmptyLineFalse_Should_KeepEmptyLines()
    {
        Assert.Equal(new[] { "a", "", "b" }, "a\n\nb".SplitLines(false));
        Assert.Equal(new[] { "a", "" }, "a\n".SplitLines(false));
    }

    [Fact]
    public void SplitLines_WithEmptyString_Should_ReturnEmptyArrayOrSingleEmptyLine()
    {
        Assert.Empty("".SplitLines());
        Assert.Equal(new[] { "" }, "".SplitLines(false));
    }

    [Fact]
    public void SplitLines_Should_KeepWhitespaceOnlyLines()
    {
        Assert.Equal(new[] { "a", "   ", "b" }, "a\n   \nb".SplitLines());
    }

    [Fact]
    public void SplitLines_WithNull_Should_ThrowArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => ((string)null).SplitLines());
    }
}
