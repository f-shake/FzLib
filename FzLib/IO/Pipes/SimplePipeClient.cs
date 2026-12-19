using System;
using System.IO;
using System.IO.Pipes;
using System.Threading;
using System.Threading.Tasks;

namespace FzLib.IO.Pipes
{
    public class SimplePipeClient : IDisposable
    {
        private CancellationTokenSource cts;
        public SimplePipeClient(string pipeName)
        {
            PipeName = pipeName ?? throw new ArgumentNullException(nameof(pipeName));
        }

        public event EventHandler<PipeMessageEventArgs> MessageReceived;

        public string PipeName { get; }
        public void Dispose()
        {
            CancellationTokenSource source = Interlocked.Exchange(ref cts, null);
            if (source != null)
            {
                try
                {
                    source.Cancel();
                }
                catch
                {
                }
                source.Dispose();
            }
        }

        public async Task ReceiveMessagesAsync()
        {
            CancellationTokenSource source = cts;
            if (source == null)
            {
                throw new InvalidOperationException("请先调用Start");
            }

            CancellationToken token = source.Token;
            while (!token.IsCancellationRequested)
            {
                using (var pipeStream = new NamedPipeClientStream(PipeName))
                {
                    await pipeStream.ConnectAsync(token);
                    using (var reader = new StreamReader(pipeStream))
                    {
                        string message;
                        try
                        {
                            message = await reader.ReadLineAsync(token);
                        }
                        catch (OperationCanceledException) when (token.IsCancellationRequested)
                        {
                            break;
                        }
                        if (message == null)
                        {
                            // 对端关闭后保持重连语义，但不要把空消息作为消息事件暴露。
                            continue;
                        }
                        if (message == "\0") break;
                        MessageReceived?.Invoke(this, new PipeMessageEventArgs(message));
                    }
                }
            }
        }

        public void Start()
        {
            cts ??= new CancellationTokenSource();
        }
    }
}
