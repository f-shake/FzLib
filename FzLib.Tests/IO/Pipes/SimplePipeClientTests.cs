using System;
using System.Collections.Generic;
using System.IO.Pipes;
using System.Text;
using System.Threading.Tasks;
using FzLib.IO.Pipes;
using Xunit;

namespace FzLib.Tests.IO.Pipes;

public class SimplePipeClientTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    private static string NewPipeName()
    {
        return "FzLibTests_" + Guid.NewGuid().ToString("N");
    }

    private static async Task WaitForReceiveLoopToEndAsync(Task receiveTask)
    {
        try
        {
            await receiveTask.WaitAsync(Timeout);
        }
        catch (OperationCanceledException)
        {
            // 取消是接收循环的正常结束方式之一。
        }
    }

    [Fact]
    public void Constructor_NullPipeName_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new SimplePipeClient(null));
    }

    [Fact]
    public void PipeName_IsExposed()
    {
        string name = NewPipeName();
        using var client = new SimplePipeClient(name);

        Assert.Equal(name, client.PipeName);
    }

    [Fact]
    public async Task ReceiveMessagesAsync_ReceivesMessageFromServer()
    {
        string name = NewPipeName();
        using var server = new SimplePipeServer(name);
        using var client = new SimplePipeClient(name);
        var received = new TaskCompletionSource<(object Sender, string Message)>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        client.MessageReceived += (sender, e) => received.TrySetResult((sender, e.Message));
        client.Start();
        Task receiveTask = client.ReceiveMessagesAsync();

        await server.SendAsync("hello").WaitAsync(Timeout);
        (object eventSender, string message) = await received.Task.WaitAsync(Timeout);

        Assert.Equal("hello", message);
        Assert.Same(client, eventSender);

        client.Dispose();
        await WaitForReceiveLoopToEndAsync(receiveTask);
    }

    [Fact]
    public async Task ReceiveMessagesAsync_ReceivesMultipleMessages()
    {
        string name = NewPipeName();
        using var server = new SimplePipeServer(name);
        using var client = new SimplePipeClient(name);
        var received = new List<string>();
        var allReceived = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        client.MessageReceived += (_, e) =>
        {
            lock (received)
            {
                received.Add(e.Message);
                if (received.Count == 3)
                {
                    allReceived.TrySetResult(true);
                }
            }
        };
        client.Start();
        Task receiveTask = client.ReceiveMessagesAsync();

        foreach (string message in new[] { "a", "b", "c" })
        {
            await server.SendAsync(message).WaitAsync(Timeout);
        }

        await allReceived.Task.WaitAsync(Timeout);
        lock (received)
        {
            Assert.Equal(new[] { "a", "b", "c" }, received.ToArray());
        }

        client.Dispose();
        await WaitForReceiveLoopToEndAsync(receiveTask);
    }

    [Fact]
    public async Task ReceiveMessagesAsync_WithoutStart_DoesNotThrowNullReferenceException()
    {
        string name = NewPipeName();
        using var client = new SimplePipeClient(name);
        Task receiveTask = client.ReceiveMessagesAsync();
        client.Dispose();

        Exception exception = await Record.ExceptionAsync(async () =>
        {
            try
            {
                await receiveTask.WaitAsync(Timeout);
            }
            catch (OperationCanceledException)
            {
            }
        });

        Assert.IsNotType<NullReferenceException>(exception);
    }

    [Fact]
    public async Task Dispose_WhileBlockedReading_CompletesReceiveLoop()
    {
        string name = NewPipeName();
        using var serverStream = new NamedPipeServerStream(
            name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
        using var client = new SimplePipeClient(name);
        client.Start();
        Task receiveTask = client.ReceiveMessagesAsync();
        await serverStream.WaitForConnectionAsync().WaitAsync(Timeout);
        await Task.Delay(200);

        client.Dispose();

        Exception exception = await Record.ExceptionAsync(() => receiveTask.WaitAsync(Timeout));
        Assert.True(
            exception is null or OperationCanceledException,
            $"Dispose 后接收循环应结束，实际异常：{exception?.GetType().Name}");
    }

    [Fact]
    public async Task ReceiveMessagesAsync_PeerClosesWithoutMessage_DoesNotRaiseNullMessage()
    {
        string name = NewPipeName();
        using var serverStream = new NamedPipeServerStream(
            name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
        using var client = new SimplePipeClient(name);
        bool wasCalled = false;
        string receivedMessage = "not-called";
        client.MessageReceived += (_, e) =>
        {
            wasCalled = true;
            receivedMessage = e.Message;
        };
        client.Start();
        Task receiveTask = client.ReceiveMessagesAsync();
        await serverStream.WaitForConnectionAsync().WaitAsync(Timeout);
        await Task.Delay(100);
        serverStream.Disconnect();

        client.Dispose();
        await WaitForReceiveLoopToEndAsync(receiveTask);

        Assert.False(wasCalled);
        Assert.Equal("not-called", receivedMessage);
    }

    [Fact]
    public async Task ReceiveMessagesAsync_ReconnectsAfterPeerClosesWithoutMessage()
    {
        string name = NewPipeName();
        using var firstServer = new NamedPipeServerStream(
            name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
        using var client = new SimplePipeClient(name);
        var received = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        client.MessageReceived += (_, e) => received.TrySetResult(e.Message);
        client.Start();
        Task receiveTask = client.ReceiveMessagesAsync();

        await firstServer.WaitForConnectionAsync().WaitAsync(Timeout);
        await Task.Delay(100);
        firstServer.Disconnect();
        firstServer.Dispose();

        using var secondServer = new NamedPipeServerStream(
            name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
        await secondServer.WaitForConnectionAsync().WaitAsync(Timeout);
        byte[] payload = Encoding.UTF8.GetBytes("after-reconnect\n");
        await secondServer.WriteAsync(payload).AsTask().WaitAsync(Timeout);
        await secondServer.FlushAsync().WaitAsync(Timeout);

        Assert.Equal("after-reconnect", await received.Task.WaitAsync(Timeout));

        client.Dispose();
        await WaitForReceiveLoopToEndAsync(receiveTask);
    }
}
