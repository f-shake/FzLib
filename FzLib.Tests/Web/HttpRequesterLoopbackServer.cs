using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace FzLib.Tests.Web;

internal sealed class HttpRequesterRecordedRequest
{
    public string Method { get; init; }

    public string Target { get; init; }

    public Dictionary<string, string> Headers { get; init; }

    public string Body { get; init; }

    public string ContentType =>
        Headers.TryGetValue("Content-Type", out string value) ? value : null;
}

internal sealed class HttpRequesterRawResponse
{
    public int StatusCode { get; init; } = 200;

    public string ReasonPhrase { get; init; } = "OK";

    public Dictionary<string, string> Headers { get; init; } = new();

    public byte[] Body { get; init; } = Array.Empty<byte>();

    public bool Chunked { get; init; }

    public bool OmitContentLength { get; init; }

    public static HttpRequesterRawResponse Json(string json, int statusCode = 200, string reasonPhrase = "OK")
        => new()
        {
            StatusCode = statusCode,
            ReasonPhrase = reasonPhrase,
            Headers = new Dictionary<string, string>
            {
                ["Content-Type"] = "application/json; charset=utf-8"
            },
            Body = Encoding.UTF8.GetBytes(json)
        };

    public static HttpRequesterRawResponse Empty(int statusCode = 200, string reasonPhrase = "OK")
        => new() { StatusCode = statusCode, ReasonPhrase = reasonPhrase };

    public async Task WriteAsync(NetworkStream stream, CancellationToken cancellationToken)
    {
        var builder = new StringBuilder();
        builder.Append("HTTP/1.1 ").Append(StatusCode).Append(' ').Append(ReasonPhrase).Append("\r\n");
        if (Chunked)
        {
            builder.Append("Transfer-Encoding: chunked\r\n");
        }
        else if (!OmitContentLength)
        {
            builder.Append("Content-Length: ").Append(Body.Length).Append("\r\n");
        }

        foreach (KeyValuePair<string, string> header in Headers)
        {
            builder.Append(header.Key).Append(": ").Append(header.Value).Append("\r\n");
        }

        builder.Append("Connection: close\r\n\r\n");
        byte[] headerBytes = Encoding.ASCII.GetBytes(builder.ToString());
        await stream.WriteAsync(headerBytes, cancellationToken).ConfigureAwait(false);

        if (Chunked)
        {
            if (Body.Length > 0)
            {
                byte[] sizeBytes = Encoding.ASCII.GetBytes(Body.Length.ToString("X") + "\r\n");
                await stream.WriteAsync(sizeBytes, cancellationToken).ConfigureAwait(false);
                await stream.WriteAsync(Body, cancellationToken).ConfigureAwait(false);
                await stream.WriteAsync(Encoding.ASCII.GetBytes("\r\n"), cancellationToken).ConfigureAwait(false);
            }

            await stream.WriteAsync(Encoding.ASCII.GetBytes("0\r\n\r\n"), cancellationToken).ConfigureAwait(false);
        }
        else if (Body.Length > 0)
        {
            await stream.WriteAsync(Body, cancellationToken).ConfigureAwait(false);
        }

        await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>
/// 仅监听回环地址、使用随机端口的极简 HTTP/1.1 服务器，供 HttpRequester 的回环测试使用。
/// 每个连接只处理一个请求，响应后立即关闭连接。
/// </summary>
internal sealed class HttpRequesterLoopbackServer : IAsyncDisposable
{
    private const int MaxHeaderBytes = 64 * 1024;
    private const int RequestTimeoutSeconds = 10;
    private readonly TcpListener _listener;
    private readonly Func<HttpRequesterRecordedRequest, CancellationToken, Task<HttpRequesterRawResponse>> _handler;
    private readonly CancellationTokenSource _cts = new();
    private readonly ConcurrentBag<Task> _connections = new();
    private readonly ConcurrentQueue<HttpRequesterRecordedRequest> _requests = new();
    private readonly Task _acceptLoop;
    private int _disposed;

    public HttpRequesterLoopbackServer(Func<HttpRequesterRecordedRequest, HttpRequesterRawResponse> handler)
        : this((request, _) => Task.FromResult(handler(request)))
    {
    }

    public HttpRequesterLoopbackServer(
        Func<HttpRequesterRecordedRequest, CancellationToken, Task<HttpRequesterRawResponse>> handler)
    {
        _handler = handler;
        _listener = new TcpListener(IPAddress.Loopback, 0);
        _listener.Start();
        Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
        _acceptLoop = Task.Run(AcceptLoopAsync);
    }

    public int Port { get; }

    public string BaseUrl => $"http://127.0.0.1:{Port}";

    public IReadOnlyList<HttpRequesterRecordedRequest> Requests => _requests.ToArray();

    private async Task AcceptLoopAsync()
    {
        try
        {
            while (!_cts.IsCancellationRequested)
            {
                TcpClient client = await _listener.AcceptTcpClientAsync(_cts.Token).ConfigureAwait(false);
                _connections.Add(HandleConnectionAsync(client));
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (SocketException)
        {
        }
        catch (ObjectDisposedException)
        {
        }
    }

    private async Task HandleConnectionAsync(TcpClient client)
    {
        using (client)
        using (var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(_cts.Token))
        {
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(RequestTimeoutSeconds));
            CancellationToken cancellationToken = timeoutCts.Token;
            try
            {
                NetworkStream stream = client.GetStream();
                HttpRequesterRecordedRequest request = await ReadRequestAsync(stream, cancellationToken)
                    .ConfigureAwait(false);
                if (request == null)
                {
                    return;
                }

                _requests.Enqueue(request);
                HttpRequesterRawResponse response = await _handler(request, cancellationToken)
                    .ConfigureAwait(false);
                if (response != null)
                {
                    await response.WriteAsync(stream, cancellationToken).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (IOException)
            {
            }
            catch (SocketException)
            {
            }
        }
    }

    private static async Task<HttpRequesterRecordedRequest> ReadRequestAsync(NetworkStream stream,
        CancellationToken cancellationToken)
    {
        using var received = new MemoryStream();
        byte[] buffer = new byte[4096];
        int headerEnd = -1;
        while (headerEnd < 0)
        {
            int read = await stream.ReadAsync(buffer, cancellationToken).ConfigureAwait(false);
            if (read == 0)
            {
                return null;
            }

            received.Write(buffer, 0, read);
            byte[] snapshot = received.ToArray();
            headerEnd = FindHeaderEnd(snapshot, snapshot.Length);
            if (headerEnd < 0 && received.Length > MaxHeaderBytes)
            {
                throw new IOException("HTTP 请求头过大");
            }
        }

        byte[] all = received.ToArray();
        string headerText = Encoding.ASCII.GetString(all, 0, headerEnd);
        string[] lines = headerText.Split("\r\n", StringSplitOptions.None);
        string[] requestLine = lines[0].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (requestLine.Length < 2)
        {
            return null;
        }

        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 1; i < lines.Length; i++)
        {
            int colon = lines[i].IndexOf(':');
            if (colon <= 0)
            {
                continue;
            }

            headers[lines[i][..colon].Trim()] = lines[i][(colon + 1)..].Trim();
        }

        using var body = new MemoryStream();
        int bodyStart = headerEnd + 4;
        if (bodyStart < all.Length)
        {
            body.Write(all, bodyStart, all.Length - bodyStart);
        }

        int contentLength = 0;
        if (headers.TryGetValue("Content-Length", out string contentLengthText)
            && int.TryParse(contentLengthText, out int parsedLength))
        {
            contentLength = parsedLength;
        }

        while (body.Length < contentLength)
        {
            int read = await stream.ReadAsync(buffer, cancellationToken).ConfigureAwait(false);
            if (read == 0)
            {
                break;
            }

            body.Write(buffer, 0, read);
        }

        byte[] bodyBytes = body.ToArray();
        return new HttpRequesterRecordedRequest
        {
            Method = requestLine[0],
            Target = requestLine[1],
            Headers = headers,
            Body = bodyBytes.Length == 0 ? string.Empty : Encoding.UTF8.GetString(bodyBytes)
        };
    }

    private static int FindHeaderEnd(byte[] buffer, int length)
    {
        for (int i = 0; i <= length - 4; i++)
        {
            if (buffer[i] == '\r' && buffer[i + 1] == '\n'
                && buffer[i + 2] == '\r' && buffer[i + 3] == '\n')
            {
                return i;
            }
        }

        return -1;
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        _cts.Cancel();
        _listener.Stop();
        try
        {
            await _acceptLoop.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        }
        catch (TimeoutException)
        {
        }
        catch (OperationCanceledException)
        {
        }

        Task[] connections = _connections.ToArray();
        try
        {
            await Task.WhenAll(connections).WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        }
        catch (Exception)
        {
        }

        _cts.Dispose();
    }
}
