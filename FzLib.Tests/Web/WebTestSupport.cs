using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using FzLib.Web;

namespace FzLib.Tests.Web;

internal sealed class WebTestDto
{
    public string Name { get; set; }

    public int Age { get; set; }
}

internal sealed class WebTestResult
{
    public string Value { get; set; }

    public int Count { get; set; }
}

internal static class WebTestJson
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    public static JsonTypeInfo<WebTestDto> Dto { get; } =
        (JsonTypeInfo<WebTestDto>)Options.GetTypeInfo(typeof(WebTestDto));

    public static JsonTypeInfo<WebTestResult> Result { get; } =
        (JsonTypeInfo<WebTestResult>)Options.GetTypeInfo(typeof(WebTestResult));

    private static JsonSerializerOptions CreateOptions()
        => new() { TypeInfoResolver = new DefaultJsonTypeInfoResolver() };
}

internal sealed class HttpRequesterSubject : HttpRequester
{
    private readonly string _baseUrl;

    public HttpRequesterSubject(HttpClient httpClient, string baseUrl) : base(httpClient)
    {
        _baseUrl = baseUrl;
    }

    public HttpRequesterSubject(string baseUrl) : base()
    {
        _baseUrl = baseUrl;
    }

    public int SendingCount { get; private set; }

    public HttpClient Client => httpClient;

    public string EffectiveBaseUrl => BaseUrl;

    protected override string BaseUrl => _baseUrl;

    protected override void OnSending()
    {
        SendingCount++;
    }
}

internal sealed class CapturedHttpRequest
{
    public HttpMethod Method { get; init; }

    public Uri Uri { get; init; }

    public string Body { get; init; }

    public string ContentType { get; init; }
}

internal sealed class HttpRequesterFakeHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _handler;
    private readonly List<CapturedHttpRequest> _requests = new();

    public HttpRequesterFakeHandler(Func<HttpRequestMessage, HttpResponseMessage> handler)
        : this((request, _) => Task.FromResult(handler(request)))
    {
    }

    public HttpRequesterFakeHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler)
    {
        _handler = handler;
    }

    public IReadOnlyList<CapturedHttpRequest> Requests => _requests;

    public int RequestCount => _requests.Count;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        string body = request.Content == null
            ? null
            : await request.Content.ReadAsStringAsync(cancellationToken);

        _requests.Add(new CapturedHttpRequest
        {
            Method = request.Method,
            Uri = request.RequestUri,
            Body = body,
            ContentType = request.Content?.Headers.ContentType?.ToString()
        });

        HttpResponseMessage response = await _handler(request, cancellationToken);
        response.RequestMessage ??= request;
        return response;
    }
}

internal sealed class HttpRequesterHangingHandler : HttpMessageHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        await Task.Delay(Timeout.Infinite, cancellationToken);
        throw new InvalidOperationException("该处理程序应当被取消，不应执行到这里。");
    }
}

internal sealed class HttpRequesterTrackingResponse : HttpResponseMessage
{
    public HttpRequesterTrackingResponse(HttpStatusCode statusCode) : base(statusCode)
    {
    }

    public bool IsDisposed { get; private set; }

    protected override void Dispose(bool disposing)
    {
        IsDisposed = true;
        base.Dispose(disposing);
    }
}

internal sealed class HttpRequesterUnknownLengthContent : HttpContent
{
    private readonly byte[] _content;

    public HttpRequesterUnknownLengthContent(byte[] content, string mediaType)
    {
        _content = content;
        Headers.ContentType = new MediaTypeHeaderValue(mediaType);
    }

    protected override Task SerializeToStreamAsync(Stream stream, TransportContext context)
        => stream.WriteAsync(_content, 0, _content.Length);

    protected override bool TryComputeLength(out long length)
    {
        length = 0;
        return false;
    }

    protected override Task<Stream> CreateContentReadStreamAsync()
        => Task.FromResult<Stream>(new MemoryStream(_content, writable: false));
}

internal static class HttpRequesterResponses
{
    public static HttpResponseMessage Json(string json, HttpStatusCode statusCode = HttpStatusCode.OK)
        => new(statusCode)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

    public static HttpResponseMessage Empty(HttpStatusCode statusCode = HttpStatusCode.OK)
        => new(statusCode)
        {
            Content = new ByteArrayContent(Array.Empty<byte>())
        };

    public static HttpResponseMessage WithUnknownLength(string json,
        HttpStatusCode statusCode = HttpStatusCode.OK)
        => new(statusCode)
        {
            Content = new HttpRequesterUnknownLengthContent(Encoding.UTF8.GetBytes(json), "application/json")
        };
}
