using FzLib.IO.Pipes;
using Xunit;

namespace FzLib.Tests.IO.Pipes;

public class PipeMessageEventArgsTests
{
    [Fact]
    public void Constructor_SetsMessage()
    {
        var args = new PipeMessageEventArgs("你好，管道");

        Assert.Equal("你好，管道", args.Message);
    }

    [Fact]
    public void Constructor_EmptyMessage_IsPreserved()
    {
        var args = new PipeMessageEventArgs(string.Empty);

        Assert.Equal(string.Empty, args.Message);
    }
}
