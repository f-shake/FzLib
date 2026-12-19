using System.Net;
using System.Net.Sockets;
using FzLib.Programming;
using FzLib.Tests.Application;
using Xunit;

namespace FzLib.Tests.Programming;

[Collection(ApplicationGlobalStateCollection.Name)]
public class TcpSingleInstanceHelperTests
{
    private static TaskCompletionSource<bool> _activationSignal;
    private static int _activationCount;

    private static Task OnActivated()
    {
        TaskCompletionSource<bool> signal = Volatile.Read(ref _activationSignal);
        if (signal == null)
        {
            return Task.CompletedTask;
        }

        Interlocked.Increment(ref _activationCount);
        signal.TrySetResult(true);
        return Task.CompletedTask;
    }

    private static TaskCompletionSource<bool> ResetActivationSignal()
    {
        var signal = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        Volatile.Write(ref _activationSignal, signal);
        Interlocked.Exchange(ref _activationCount, 0);
        return signal;
    }

    [Fact]
    public void StaticMembers_HaveExpectedValues()
    {
        Assert.Equal("ACTIVATE", TcpSingleInstanceHelper.ActivateCommand);
        Assert.InRange(TcpSingleInstanceHelper.TcpPort, 10000, 65534);
        Assert.Equal(TimeSpan.FromSeconds(0.2), TcpSingleInstanceHelper.ConnectTimeout);
    }

    [Fact]
    public void Dispose_WhenListenerWasNeverStarted_DoesNotThrow()
    {
        TcpSingleInstanceHelper.Dispose();
        TcpSingleInstanceHelper.Dispose();

        Assert.True(true);
    }

    [Fact]
    public void ConnectTimeout_CanBeSetAndRestored()
    {
        TimeSpan original = TcpSingleInstanceHelper.ConnectTimeout;
        try
        {
            TimeSpan value = TimeSpan.FromMilliseconds(37);
            TcpSingleInstanceHelper.ConnectTimeout = value;
            Assert.Equal(value, TcpSingleInstanceHelper.ConnectTimeout);
        }
        finally
        {
            TcpSingleInstanceHelper.ConnectTimeout = original;
        }
    }

    [Fact]
    public async Task EnsureSingleInstance_FirstCallStartsListener_SecondCallNotifiesAndReturnsFalse()
    {
        TcpSingleInstanceHelper.Dispose();
        SkipIfPortIsOccupied();
        TaskCompletionSource<bool> signal = ResetActivationSignal();
        try
        {
            Assert.True(TcpSingleInstanceHelper.EnsureSingleInstance(OnActivated));
            Assert.False(TcpSingleInstanceHelper.EnsureSingleInstance(OnActivated));

            await signal.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(1, Volatile.Read(ref _activationCount));
        }
        finally
        {
            TcpSingleInstanceHelper.Dispose();
            Volatile.Write(ref _activationSignal, null);
        }
    }

    [Fact]
    public async Task EnsureSingleInstanceAsync_FirstCallStartsListener_SecondCallNotifiesAndReturnsFalse()
    {
        TcpSingleInstanceHelper.Dispose();
        SkipIfPortIsOccupied();
        TaskCompletionSource<bool> signal = ResetActivationSignal();
        try
        {
            Assert.True(await TcpSingleInstanceHelper.EnsureSingleInstanceAsync(OnActivated)
                .WaitAsync(TimeSpan.FromSeconds(5)));
            Assert.False(await TcpSingleInstanceHelper.EnsureSingleInstanceAsync(OnActivated)
                .WaitAsync(TimeSpan.FromSeconds(5)));

            await signal.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(1, Volatile.Read(ref _activationCount));
        }
        finally
        {
            TcpSingleInstanceHelper.Dispose();
            Volatile.Write(ref _activationSignal, null);
        }
    }

    [Fact]
    public void Dispose_AfterListening_ReleasesPort()
    {
        TcpSingleInstanceHelper.Dispose();
        SkipIfPortIsOccupied();
        try
        {
            Assert.True(TcpSingleInstanceHelper.EnsureSingleInstance(OnActivated));
            TcpSingleInstanceHelper.Dispose();

            // 端口已释放时，应能再次绑定同一端口。
            var probe = new TcpListener(IPAddress.Loopback, TcpSingleInstanceHelper.TcpPort);
            try
            {
                probe.Start();
            }
            finally
            {
                probe.Stop();
            }
        }
        finally
        {
            TcpSingleInstanceHelper.Dispose();
        }
    }

    [Fact]
    public async Task Listener_ShouldNotBeBlockedBySilentClient()
    {
        TcpSingleInstanceHelper.Dispose();
        SkipIfPortIsOccupied();
        TaskCompletionSource<bool> signal = ResetActivationSignal();
        TcpClient silentClient = null;
        try
        {
            Assert.True(TcpSingleInstanceHelper.EnsureSingleInstance(OnActivated));
            silentClient = new TcpClient();
            await silentClient.ConnectAsync("127.0.0.1", TcpSingleInstanceHelper.TcpPort)
                .WaitAsync(TimeSpan.FromSeconds(5));

            // 只建立连接、不发送 ACTIVATE，也不关闭连接，模拟卡住的客户端。
            Assert.False(TcpSingleInstanceHelper.EnsureSingleInstance(OnActivated));

            await signal.Task.WaitAsync(TimeSpan.FromSeconds(2));
            Assert.True(signal.Task.IsCompleted);
        }
        finally
        {
            silentClient?.Dispose();
            TcpSingleInstanceHelper.Dispose();
        }
    }

    [Fact]
    public async Task Listener_CallbackException_ShouldBeObservable()
    {
        TcpSingleInstanceHelper.Dispose();
        SkipIfPortIsOccupied();
        var signal = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
        void OnActivationFailed(Exception exception) => signal.TrySetResult(exception);
        TcpSingleInstanceHelper.ActivationFailed += OnActivationFailed;
        try
        {
            Func<Task> throwingCallback = async () =>
            {
                await Task.Yield();
                throw new InvalidOperationException("激活回调失败");
            };

            Assert.True(TcpSingleInstanceHelper.EnsureSingleInstance(throwingCallback));
            Assert.False(TcpSingleInstanceHelper.EnsureSingleInstance(OnActivated));

            Exception captured = await signal.Task.WaitAsync(TimeSpan.FromSeconds(2));
            Assert.IsType<InvalidOperationException>(captured);
        }
        finally
        {
            TcpSingleInstanceHelper.ActivationFailed -= OnActivationFailed;
            TcpSingleInstanceHelper.Dispose();
        }
    }

    private static void SkipIfPortIsOccupied()
    {
        TcpListener listener = new TcpListener(IPAddress.Loopback, TcpSingleInstanceHelper.TcpPort);
        try
        {
            listener.Start();
        }
        catch (SocketException)
        {
            Assert.Skip($"端口{TcpSingleInstanceHelper.TcpPort}已被其它进程占用，跳过单实例测试。");
        }
        finally
        {
            listener.Stop();
        }
    }
}
