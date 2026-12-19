using System;
using System.IO;
using System.IO.Pipes;
using System.Threading.Tasks;
using FzLib.IO.Pipes;
using Xunit;

namespace FzLib.Tests.IO.Pipes;

public class SimplePipeServerTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    private static string NewPipeName()
    {
        return "FzLibTests_" + Guid.NewGuid().ToString("N");
    }

    [Fact]
    public void Constructor_NullPipeName_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new SimplePipeServer(null));
    }

    [Fact]
    public void PipeName_IsExposed()
    {
        string name = NewPipeName();
        using var server = new SimplePipeServer(name);

        Assert.Equal(name, server.PipeName);
    }

    [Fact]
    public async Task SendAsync_WritesLineToConnectedClient()
    {
        string name = NewPipeName();
        using var server = new SimplePipeServer(name);
        Task sendTask = server.SendAsync("你好，管道").WaitAsync(Timeout);
        using var client = new NamedPipeClientStream(".", name, PipeDirection.InOut, PipeOptions.Asynchronous);

        await client.ConnectAsync(5000).WaitAsync(Timeout);
        using var reader = new StreamReader(client);
        string line = await reader.ReadLineAsync().WaitAsync(Timeout);
        await sendTask;

        Assert.Equal("你好，管道", line);
    }

    [Fact]
    public async Task SendAsync_CallsSequentially_ReuseServerStream()
    {
        string name = NewPipeName();
        using var server = new SimplePipeServer(name);
        string[] messages = ["one", "二", "three"];

        foreach (string message in messages)
        {
            Task sendTask = server.SendAsync(message).WaitAsync(Timeout);
            using var client = new NamedPipeClientStream(".", name, PipeDirection.InOut, PipeOptions.Asynchronous);
            await client.ConnectAsync(5000).WaitAsync(Timeout);
            using var reader = new StreamReader(client);
            string line = await reader.ReadLineAsync().WaitAsync(Timeout);
            await sendTask;

            Assert.Equal(message, line);
        }
    }

    [Fact]
    public void Dispose_CanBeCalledRepeatedly()
    {
        var server = new SimplePipeServer(NewPipeName());
        server.Dispose();
        server.Dispose();
    }

    [Fact]
    public async Task Dispose_CancelsPendingSendAsync()
    {
        var server = new SimplePipeServer(NewPipeName());
        Task sendTask = server.SendAsync("never-received");

        server.Dispose();

        Exception exception = await Record.ExceptionAsync(async () =>
            await sendTask.WaitAsync(Timeout)).AsTask().WaitAsync(Timeout);
        Assert.NotNull(exception);
        Assert.True(
            exception is OperationCanceledException or ObjectDisposedException or IOException,
            $"不应为 {exception.GetType().Name}: {exception.Message}");
    }
}
