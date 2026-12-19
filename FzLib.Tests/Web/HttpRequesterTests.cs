using System.Net;
using System.Text.Json.Serialization.Metadata;
using FzLib.Web;
using Xunit;

namespace FzLib.Tests.Web;

public class HttpRequesterTests
{
    private static WebTestDto CreateDto() => new() { Name = "Alice", Age = 30 };

    private static HttpRequesterFakeHandler CreateHandler()
        => new(_ => HttpRequesterResponses.Json("{\"Name\":\"Alice\",\"Age\":30}"));

    [Fact]
    public async Task OnSending_BaseImplementation_DoesNotPreventRequest()
    {
        var handler = new HttpRequesterFakeHandler(_ => HttpRequesterResponses.Empty());
        using var client = new HttpClient(handler);
        using var requester = new HttpRequester(client);

        await requester.PostAsync("http://api.test/ping").WaitAsync(TimeSpan.FromSeconds(5));

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("http://api.test/ping", request.Uri.AbsoluteUri);
    }

    [Fact]
    public async Task GetObjectAsync_WithSuccessfulJsonResponse_ReturnsDeserializedObject()
    {
        var handler = new HttpRequesterFakeHandler(_ =>
            HttpRequesterResponses.Json("{\"Name\":\"Alice\",\"Age\":30}"));
        using var client = new HttpClient(handler);
        using var requester = new HttpRequesterSubject(client, "http://api.test/");

        var result = await requester.GetObjectAsync("items", WebTestJson.Dto)
            .WaitAsync(TimeSpan.FromSeconds(5));

        Assert.NotNull(result);
        Assert.Equal("Alice", result.Name);
        Assert.Equal(30, result.Age);
        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("http://api.test/items", request.Uri.AbsoluteUri);
        Assert.Null(request.Body);
        Assert.Equal(1, requester.SendingCount);
    }

    [Theory]
    [InlineData("http://api.test/", "items", "http://api.test/items")]
    [InlineData("http://api.test/v1/", "items", "http://api.test/v1/items")]
    [InlineData("http://api.test/v1", "items", "http://api.test/v1/items")]
    [InlineData("http://api.test", "items", "http://api.test/items")]
    public async Task GetObjectAsync_CombinesBaseUrlAndEndpoint(string baseUrl, string endpoint,
        string expectedUrl)
    {
        var handler = CreateHandler();
        using var client = new HttpClient(handler);
        using var requester = new HttpRequesterSubject(client, baseUrl);

        await requester.GetObjectAsync(endpoint, WebTestJson.Dto).WaitAsync(TimeSpan.FromSeconds(5));

        var request = Assert.Single(handler.Requests);
        Assert.Equal(expectedUrl, request.Uri.AbsoluteUri);
    }

    [Fact]
    public async Task GetObjectAsync_WithWhitespaceBaseUrl_UsesEndpointAsIs()
    {
        var handler = CreateHandler();
        using var client = new HttpClient(handler);
        using var requester = new HttpRequesterSubject(client, "   ");

        await requester.GetObjectAsync("http://api.test/absolute", WebTestJson.Dto)
            .WaitAsync(TimeSpan.FromSeconds(5));

        var request = Assert.Single(handler.Requests);
        Assert.Equal("http://api.test/absolute", request.Uri.AbsoluteUri);
    }

    [Fact]
    public async Task GetObjectAsync_WithQuery_AppendsEscapedQueryString()
    {
        var handler = CreateHandler();
        using var client = new HttpClient(handler);
        using var requester = new HttpRequesterSubject(client, "http://api.test");
        var query = new List<(string Key, string Value)>
        {
            ("q", "a b&c"),
            ("page", "1")
        };

        await requester.GetObjectAsync("items", WebTestJson.Dto, query).WaitAsync(TimeSpan.FromSeconds(5));

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("/items", request.Uri.AbsolutePath);
        Assert.Equal("?q=a%20b%26c&page=1", request.Uri.Query);
        Assert.Equal(1, requester.SendingCount);
    }

    [Fact]
    public async Task GetObjectAsync_WithEmptyQuery_DoesNotAppendQuestionMark()
    {
        var handler = CreateHandler();
        using var client = new HttpClient(handler);
        using var requester = new HttpRequesterSubject(client, "http://api.test");

        await requester.GetObjectAsync("items", WebTestJson.Dto, new List<(string Key, string Value)>())
            .WaitAsync(TimeSpan.FromSeconds(5));

        var request = Assert.Single(handler.Requests);
        Assert.Equal("/items", request.Uri.AbsolutePath);
        Assert.Equal(string.Empty, request.Uri.Query);
    }

    [Fact]
    public async Task GetObjectAsync_WithNullQuery_Throws()
    {
        var handler = CreateHandler();
        using var client = new HttpClient(handler);
        using var requester = new HttpRequesterSubject(client, "http://api.test");

        await Assert.ThrowsAnyAsync<Exception>(() =>
            requester.GetObjectAsync("items", WebTestJson.Dto, (ICollection<(string Key, string Value)>)null));

        Assert.Equal(0, handler.RequestCount);
    }

    [Fact]
    public async Task GetObjectAsync_WithUnknownLengthContent_StillDeserializes()
    {
        var handler = new HttpRequesterFakeHandler(_ =>
            HttpRequesterResponses.WithUnknownLength("{\"Name\":\"Chunked\",\"Age\":7}"));
        using var client = new HttpClient(handler);
        using var requester = new HttpRequesterSubject(client, "http://api.test");

        var result = await requester.GetObjectAsync("items", WebTestJson.Dto)
            .WaitAsync(TimeSpan.FromSeconds(5));

        Assert.NotNull(result);
        Assert.Equal("Chunked", result.Name);
        Assert.Equal(7, result.Age);
    }

    [Fact]
    public async Task GetObjectAsync_WithNotFound_Throws()
    {
        var handler = new HttpRequesterFakeHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound));
        using var client = new HttpClient(handler);
        using var requester = new HttpRequesterSubject(client, "http://api.test");

        var exception = await Assert.ThrowsAnyAsync<Exception>(() =>
            requester.GetObjectAsync("missing", WebTestJson.Dto).WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.IsNotType<TimeoutException>(exception);
    }

    [Fact]
    public async Task GetObjectAsync_WithNotFound_ShouldThrowHttpStatusCodeExceptionWith404()
    {
        var handler = new HttpRequesterFakeHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound));
        using var client = new HttpClient(handler);
        using var requester = new HttpRequesterSubject(client, "http://api.test");

        var exception = await Assert.ThrowsAsync<HttpStatusCodeException>(
            () => requester.GetObjectAsync("missing", WebTestJson.Dto));

        Assert.Equal(HttpStatusCode.NotFound, exception.StatusCode);
    }

    [Fact]
    public async Task GetObjectAsync_WithServerError_ThrowsHttpStatusCodeExceptionWithFirstLine()
    {
        var handler = new HttpRequesterFakeHandler(_ =>
            HttpRequesterResponses.Json("boom\r\nsecond line", HttpStatusCode.InternalServerError));
        using var client = new HttpClient(handler);
        using var requester = new HttpRequesterSubject(client, "http://api.test");

        var exception = await Assert.ThrowsAsync<HttpStatusCodeException>(
            () => requester.GetObjectAsync("items", WebTestJson.Dto).WaitAsync(TimeSpan.FromSeconds(5)));

        Assert.Equal(HttpStatusCode.InternalServerError, exception.StatusCode);
        Assert.Contains("500 服务器错误", exception.Message);
        Assert.Contains("/items", exception.Message);
        Assert.Contains("boom", exception.Message);
        Assert.DoesNotContain("second line", exception.Message);
    }

    [Fact]
    public async Task GetObjectAsync_WithClientError_ThrowsHttpStatusCodeExceptionWithStatusAndFirstLine()
    {
        var handler = new HttpRequesterFakeHandler(_ =>
            HttpRequesterResponses.Json("bad request\r\nmore details", HttpStatusCode.BadRequest));
        using var client = new HttpClient(handler);
        using var requester = new HttpRequesterSubject(client, "http://api.test");

        var exception = await Assert.ThrowsAsync<HttpStatusCodeException>(
            () => requester.GetObjectAsync("items", WebTestJson.Dto).WaitAsync(TimeSpan.FromSeconds(5)));

        Assert.Equal(HttpStatusCode.BadRequest, exception.StatusCode);
        Assert.Contains("400 BadRequest", exception.Message);
        Assert.Contains("bad request", exception.Message);
        Assert.DoesNotContain("more details", exception.Message);
    }

    [Fact]
    public async Task GetObjectAsync_WhenHttpClientTimesOut_ThrowsTimeoutException()
    {
        using var client = new HttpClient(new HttpRequesterHangingHandler())
        {
            Timeout = TimeSpan.FromMilliseconds(100)
        };
        using var requester = new HttpRequesterSubject(client, "http://api.test");

        var exception = await Assert.ThrowsAsync<TimeoutException>(
            () => requester.GetObjectAsync("slow", WebTestJson.Dto).WaitAsync(TimeSpan.FromSeconds(5)));

        Assert.Contains("服务器请求超时", exception.Message);
        Assert.IsAssignableFrom<OperationCanceledException>(exception.InnerException);
    }

    [Fact]
    public async Task GetObjectAsync_WhenCallerCancels_ShouldPropagateOperationCanceledException()
    {
        using var client = new HttpClient(new HttpRequesterHangingHandler());
        using var requester = new HttpRequesterSubject(client, "http://api.test");
        using var cts = new CancellationTokenSource();

        Task<WebTestDto> task = requester.GetObjectAsync("slow", WebTestJson.Dto, cts.Token);
        cts.CancelAfter(50);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => task.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task PostAsync_WithoutBody_ReturnsSuccessfullyAndCallsOnSending()
    {
        var handler = new HttpRequesterFakeHandler(_ => HttpRequesterResponses.Empty());
        using var client = new HttpClient(handler);
        using var requester = new HttpRequesterSubject(client, "http://api.test");

        await requester.PostAsync("ping").WaitAsync(TimeSpan.FromSeconds(5));

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("http://api.test/ping", request.Uri.AbsoluteUri);
        Assert.True(string.IsNullOrEmpty(request.Body));
        Assert.Equal(1, requester.SendingCount);
    }

    [Fact]
    public async Task PostAsync_WithData_SerializesJsonBodyAndContentType()
    {
        var handler = new HttpRequesterFakeHandler(_ => HttpRequesterResponses.Empty());
        using var client = new HttpClient(handler);
        using var requester = new HttpRequesterSubject(client, "http://api.test");

        await requester.PostAsync("items", CreateDto(), WebTestJson.Dto).WaitAsync(TimeSpan.FromSeconds(5));

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("http://api.test/items", request.Uri.AbsoluteUri);
        Assert.Equal("{\"Name\":\"Alice\",\"Age\":30}", request.Body);
        Assert.NotNull(request.ContentType);
        Assert.StartsWith("application/json", request.ContentType);
        Assert.Equal(1, requester.SendingCount);
    }

    [Fact]
    public async Task PostAsync_WithData_InvalidArguments_ThrowWithoutSendingRequest()
    {
        var handler = new HttpRequesterFakeHandler(_ => HttpRequesterResponses.Empty());
        using var client = new HttpClient(handler);
        using var requester = new HttpRequesterSubject(client, "http://api.test");
        WebTestDto dto = CreateDto();

        await Assert.ThrowsAnyAsync<ArgumentException>(
            () => requester.PostAsync<WebTestDto>(null, dto, WebTestJson.Dto)
                .WaitAsync(TimeSpan.FromSeconds(5)));
        await Assert.ThrowsAnyAsync<ArgumentException>(
            () => requester.PostAsync<WebTestDto>(string.Empty, dto, WebTestJson.Dto)
                .WaitAsync(TimeSpan.FromSeconds(5)));
        await Assert.ThrowsAnyAsync<ArgumentException>(
            () => requester.PostAsync<WebTestDto>("   ", dto, WebTestJson.Dto)
                .WaitAsync(TimeSpan.FromSeconds(5)));
        await Assert.ThrowsAsync<ArgumentNullException>(
            () => requester.PostAsync<WebTestDto>("items", null, WebTestJson.Dto)
                .WaitAsync(TimeSpan.FromSeconds(5)));
        await Assert.ThrowsAsync<ArgumentNullException>(
            () => requester.PostAsync<WebTestDto>("items", dto, null)
                .WaitAsync(TimeSpan.FromSeconds(5)));

        Assert.Equal(0, handler.RequestCount);
    }

    [Fact]
    public async Task PostAsync_WithResult_ReturnsDeserializedResult()
    {
        var handler = new HttpRequesterFakeHandler(_ =>
            HttpRequesterResponses.Json("{\"Value\":\"ok\",\"Count\":2}"));
        using var client = new HttpClient(handler);
        using var requester = new HttpRequesterSubject(client, "http://api.test");

        var result = await requester.PostAsync("echo", WebTestJson.Result)
            .WaitAsync(TimeSpan.FromSeconds(5));

        Assert.NotNull(result);
        Assert.Equal("ok", result.Value);
        Assert.Equal(2, result.Count);
        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("http://api.test/echo", request.Uri.AbsoluteUri);
        Assert.True(string.IsNullOrEmpty(request.Body));
        Assert.Equal(1, requester.SendingCount);
    }

    [Fact]
    public async Task PostAsync_WithResultAndData_ReturnsDeserializedResult()
    {
        var handler = new HttpRequesterFakeHandler(_ =>
            HttpRequesterResponses.Json("{\"Value\":\"ok\",\"Count\":2}"));
        using var client = new HttpClient(handler);
        using var requester = new HttpRequesterSubject(client, "http://api.test");

        var result = await requester.PostAsync("echo", WebTestJson.Result, CreateDto(), WebTestJson.Dto)
            .WaitAsync(TimeSpan.FromSeconds(5));

        Assert.NotNull(result);
        Assert.Equal("ok", result.Value);
        Assert.Equal(2, result.Count);
        var request = Assert.Single(handler.Requests);
        Assert.Equal("{\"Name\":\"Alice\",\"Age\":30}", request.Body);
        Assert.StartsWith("application/json", request.ContentType);
        Assert.Equal(1, requester.SendingCount);
    }

    [Fact]
    public async Task PostAsync_WithResult_EmptyResponse_ReturnsDefault()
    {
        var handler = new HttpRequesterFakeHandler(_ => HttpRequesterResponses.Empty());
        using var client = new HttpClient(handler);
        using var requester = new HttpRequesterSubject(client, "http://api.test");

        var result = await requester.PostAsync("echo", WebTestJson.Result)
            .WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Null(result);
    }

    [Fact]
    public async Task PostAsync_WithResultAndData_EmptyResponse_ReturnsDefault()
    {
        var handler = new HttpRequesterFakeHandler(_ => HttpRequesterResponses.Empty());
        using var client = new HttpClient(handler);
        using var requester = new HttpRequesterSubject(client, "http://api.test");

        var result = await requester.PostAsync("echo", WebTestJson.Result, CreateDto(), WebTestJson.Dto)
            .WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Null(result);
    }

    [Fact]
    public async Task PostAsync_WithEmptyContentWithoutContentLength_ReturnsDefault()
    {
        var handler = new HttpRequesterFakeHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new HttpRequesterUnknownLengthContent(Array.Empty<byte>(), "application/json")
        });
        using var client = new HttpClient(handler);
        using var requester = new HttpRequesterSubject(client, "http://api.test");

        var withoutData = await requester.PostAsync("echo", WebTestJson.Result)
            .WaitAsync(TimeSpan.FromSeconds(5));
        var withData = await requester.PostAsync("echo", WebTestJson.Result, CreateDto(), WebTestJson.Dto)
            .WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Null(withoutData);
        Assert.Null(withData);
    }

    [Fact]
    public async Task PostAsync_WithResult_InvalidArguments_ThrowWithoutSendingRequest()
    {
        var handler = new HttpRequesterFakeHandler(_ => HttpRequesterResponses.Empty());
        using var client = new HttpClient(handler);
        using var requester = new HttpRequesterSubject(client, "http://api.test");

        await Assert.ThrowsAnyAsync<ArgumentException>(
            () => requester.PostAsync<WebTestResult>(null, WebTestJson.Result)
                .WaitAsync(TimeSpan.FromSeconds(5)));
        await Assert.ThrowsAnyAsync<ArgumentException>(
            () => requester.PostAsync<WebTestResult>(string.Empty, WebTestJson.Result)
                .WaitAsync(TimeSpan.FromSeconds(5)));
        await Assert.ThrowsAnyAsync<ArgumentException>(
            () => requester.PostAsync<WebTestResult>("   ", WebTestJson.Result)
                .WaitAsync(TimeSpan.FromSeconds(5)));
        await Assert.ThrowsAsync<ArgumentNullException>(
            () => requester.PostAsync<WebTestResult>("items", (JsonTypeInfo<WebTestResult>)null)
                .WaitAsync(TimeSpan.FromSeconds(5)));

        Assert.Equal(0, handler.RequestCount);
    }

    [Fact]
    public async Task PostAsync_WithResultAndData_InvalidArguments_ThrowWithoutSendingRequest()
    {
        var handler = new HttpRequesterFakeHandler(_ => HttpRequesterResponses.Empty());
        using var client = new HttpClient(handler);
        using var requester = new HttpRequesterSubject(client, "http://api.test");
        WebTestDto dto = CreateDto();

        await Assert.ThrowsAnyAsync<ArgumentException>(
            () => requester.PostAsync<WebTestDto, WebTestResult>(null, WebTestJson.Result, dto, WebTestJson.Dto)
                .WaitAsync(TimeSpan.FromSeconds(5)));
        await Assert.ThrowsAnyAsync<ArgumentException>(
            () => requester.PostAsync<WebTestDto, WebTestResult>(string.Empty, WebTestJson.Result, dto,
                WebTestJson.Dto).WaitAsync(TimeSpan.FromSeconds(5)));
        await Assert.ThrowsAnyAsync<ArgumentException>(
            () => requester.PostAsync<WebTestDto, WebTestResult>("   ", WebTestJson.Result, dto,
                WebTestJson.Dto).WaitAsync(TimeSpan.FromSeconds(5)));
        await Assert.ThrowsAsync<ArgumentNullException>(
            () => requester.PostAsync<WebTestDto, WebTestResult>("items", null, dto, WebTestJson.Dto)
                .WaitAsync(TimeSpan.FromSeconds(5)));
        await Assert.ThrowsAsync<ArgumentNullException>(
            () => requester.PostAsync<WebTestDto, WebTestResult>("items", WebTestJson.Result, null,
                WebTestJson.Dto).WaitAsync(TimeSpan.FromSeconds(5)));
        await Assert.ThrowsAsync<ArgumentNullException>(
            () => requester.PostAsync<WebTestDto, WebTestResult>("items", WebTestJson.Result, dto, null)
                .WaitAsync(TimeSpan.FromSeconds(5)));

        Assert.Equal(0, handler.RequestCount);
    }

    [Fact]
    public async Task PostAsync_AllOverloads_WithServerError_ThrowHttpStatusCodeException()
    {
        var handler = new HttpRequesterFakeHandler(_ =>
            HttpRequesterResponses.Json("server boom\r\nstack trace", HttpStatusCode.InternalServerError));
        using var client = new HttpClient(handler);
        using var requester = new HttpRequesterSubject(client, "http://api.test");
        WebTestDto dto = CreateDto();

        var withoutBody = await Assert.ThrowsAsync<HttpStatusCodeException>(
            () => requester.PostAsync("a").WaitAsync(TimeSpan.FromSeconds(5)));
        var withData = await Assert.ThrowsAsync<HttpStatusCodeException>(
            () => requester.PostAsync("b", dto, WebTestJson.Dto).WaitAsync(TimeSpan.FromSeconds(5)));
        var withResult = await Assert.ThrowsAsync<HttpStatusCodeException>(
            () => requester.PostAsync("c", WebTestJson.Result).WaitAsync(TimeSpan.FromSeconds(5)));
        var withResultAndData = await Assert.ThrowsAsync<HttpStatusCodeException>(
            () => requester.PostAsync("d", WebTestJson.Result, dto, WebTestJson.Dto)
                .WaitAsync(TimeSpan.FromSeconds(5)));

        foreach (HttpStatusCodeException exception in new[] { withoutBody, withData, withResult, withResultAndData })
        {
            Assert.Equal(HttpStatusCode.InternalServerError, exception.StatusCode);
            Assert.Contains("500 服务器错误", exception.Message);
            Assert.Contains("server boom", exception.Message);
            Assert.DoesNotContain("stack trace", exception.Message);
        }

        Assert.Equal(4, handler.RequestCount);
    }

    [Fact]
    public async Task PostAsync_WithNotFound_ThrowsHttpStatusCodeExceptionWith404()
    {
        var handler = new HttpRequesterFakeHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound));
        using var client = new HttpClient(handler);
        using var requester = new HttpRequesterSubject(client, "http://api.test");

        var exception = await Assert.ThrowsAsync<HttpStatusCodeException>(
            () => requester.PostAsync("missing").WaitAsync(TimeSpan.FromSeconds(5)));

        Assert.Equal(HttpStatusCode.NotFound, exception.StatusCode);
        Assert.Contains("404 资源不存在", exception.Message);
        Assert.Contains("/missing", exception.Message);
    }

    [Fact]
    public async Task PostAsync_WithContentWithoutContentLength_ShouldDeserializeBody()
    {
        var handler = new HttpRequesterFakeHandler(_ =>
            HttpRequesterResponses.WithUnknownLength("{\"Value\":\"chunked\",\"Count\":1}"));
        using var client = new HttpClient(handler);
        using var requester = new HttpRequesterSubject(client, "http://api.test");

        var withoutData = await requester.PostAsync("echo", WebTestJson.Result);
        Assert.NotNull(withoutData);
        Assert.Equal("chunked", withoutData.Value);

        var withData = await requester.PostAsync("echo", WebTestJson.Result, CreateDto(), WebTestJson.Dto);
        Assert.NotNull(withData);
        Assert.Equal("chunked", withData.Value);
    }

    [Fact]
    public async Task PostAsync_WhenHttpClientTimesOut_ThrowsTimeoutException()
    {
        using var client = new HttpClient(new HttpRequesterHangingHandler())
        {
            Timeout = TimeSpan.FromMilliseconds(100)
        };
        using var requester = new HttpRequesterSubject(client, "http://api.test");

        var exception = await Assert.ThrowsAsync<TimeoutException>(
            () => requester.PostAsync("slow").WaitAsync(TimeSpan.FromSeconds(5)));

        Assert.Contains("服务器请求超时", exception.Message);
        Assert.IsAssignableFrom<OperationCanceledException>(exception.InnerException);
    }

    [Fact]
    public async Task PostAsync_WhenCallerCancels_ShouldPropagateOperationCanceledException()
    {
        using var client = new HttpClient(new HttpRequesterHangingHandler());
        using var requester = new HttpRequesterSubject(client, "http://api.test");
        using var cts = new CancellationTokenSource();

        Task task = requester.PostAsync("slow", cts.Token);
        cts.CancelAfter(50);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => task.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task PostAsync_ShouldDisposeResponse()
    {
        HttpRequesterTrackingResponse response = new(HttpStatusCode.OK)
        {
            Content = new StringContent(string.Empty)
        };
        var handler = new HttpRequesterFakeHandler(_ => response);
        using var client = new HttpClient(handler);
        using var requester = new HttpRequesterSubject(client, "http://api.test");

        await requester.PostAsync("items");

        Assert.True(response.IsDisposed);
    }

    [Fact]
    public async Task GetObjectAsync_ShouldDisposeResponse()
    {
        HttpRequesterTrackingResponse response = new(HttpStatusCode.OK)
        {
            Content = new StringContent("{\"Name\":\"Alice\",\"Age\":30}")
        };
        var handler = new HttpRequesterFakeHandler(_ => response);
        using var client = new HttpClient(handler);
        using var requester = new HttpRequesterSubject(client, "http://api.test");

        await requester.GetObjectAsync("items", WebTestJson.Dto);

        Assert.True(response.IsDisposed);
    }

    [Fact]
    public async Task Dispose_WithDefaultConstructor_DisposesOwnedHttpClient()
    {
        var requester = new HttpRequesterSubject("http://api.test");
        HttpClient client = requester.Client;
        requester.Dispose();
        requester.Dispose();

        await Assert.ThrowsAnyAsync<ObjectDisposedException>(
            async () => await client.GetAsync("http://api.test/ping").WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task Dispose_WithInjectedHttpClient_DoesNotDisposeClient()
    {
        var handler = new HttpRequesterFakeHandler(_ => HttpRequesterResponses.Json("{}"));
        using var client = new HttpClient(handler);
        var requester = new HttpRequesterSubject(client, "http://api.test");

        requester.Dispose();

        using HttpResponseMessage response = await client.GetAsync("http://api.test/ping")
            .WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
