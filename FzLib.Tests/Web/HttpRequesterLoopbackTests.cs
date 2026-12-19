using Xunit;

namespace FzLib.Tests.Web;

public class HttpRequesterLoopbackTests
{
    [Fact]
    public async Task GetObjectAsync_OverLoopbackHttp_DeserializesResponse()
    {
        await using var server = new HttpRequesterLoopbackServer(_ =>
            HttpRequesterRawResponse.Json("{\"Name\":\"Alice\",\"Age\":31}"));
        using var requester = new HttpRequesterSubject(server.BaseUrl);

        WebTestDto result = await requester.GetObjectAsync("items", WebTestJson.Dto)
            .WaitAsync(TimeSpan.FromSeconds(10));

        Assert.NotNull(result);
        Assert.Equal("Alice", result.Name);
        Assert.Equal(31, result.Age);
        var request = Assert.Single(server.Requests);
        Assert.Equal("GET", request.Method);
        Assert.Equal("/items", request.Target);
        Assert.Equal(1, requester.SendingCount);
    }

    [Fact]
    public async Task GetObjectAsync_OverLoopbackHttp_WithQuery_ReceivesEscapedQuery()
    {
        await using var server = new HttpRequesterLoopbackServer(_ =>
            HttpRequesterRawResponse.Json("{\"Name\":\"Alice\",\"Age\":31}"));
        using var requester = new HttpRequesterSubject(server.BaseUrl);
        var query = new List<(string Key, string Value)> { ("q", "a b") };

        await requester.GetObjectAsync("items", WebTestJson.Dto, query).WaitAsync(TimeSpan.FromSeconds(10));

        var request = Assert.Single(server.Requests);
        Assert.Equal("/items?q=a%20b", request.Target);
    }

    [Fact]
    public async Task PostAsync_OverLoopbackHttp_SendsJsonBodyAndReadsResponse()
    {
        await using var server = new HttpRequesterLoopbackServer(_ =>
            HttpRequesterRawResponse.Json("{\"Value\":\"ok\",\"Count\":5}"));
        using var requester = new HttpRequesterSubject(server.BaseUrl);
        var dto = new WebTestDto { Name = "Alice", Age = 30 };

        WebTestResult result = await requester.PostAsync("echo", WebTestJson.Result, dto, WebTestJson.Dto)
            .WaitAsync(TimeSpan.FromSeconds(10));

        Assert.NotNull(result);
        Assert.Equal("ok", result.Value);
        Assert.Equal(5, result.Count);
        var request = Assert.Single(server.Requests);
        Assert.Equal("POST", request.Method);
        Assert.Equal("/echo", request.Target);
        Assert.Equal("{\"Name\":\"Alice\",\"Age\":30}", request.Body);
        Assert.NotNull(request.ContentType);
        Assert.StartsWith("application/json", request.ContentType);
    }

    [Fact]
    public async Task PostAsync_WithoutBody_OverLoopbackHttp_ReturnsSuccessfully()
    {
        await using var server = new HttpRequesterLoopbackServer(_ => HttpRequesterRawResponse.Empty());
        using var requester = new HttpRequesterSubject(server.BaseUrl);

        await requester.PostAsync("ping").WaitAsync(TimeSpan.FromSeconds(10));

        var request = Assert.Single(server.Requests);
        Assert.Equal("POST", request.Method);
        Assert.Equal("/ping", request.Target);
        Assert.Equal(string.Empty, request.Body);
    }

    [Fact]
    public async Task GetObjectAsync_OverLoopbackHttp_WithServerError_ThrowsHttpStatusCodeException()
    {
        await using var server = new HttpRequesterLoopbackServer(_ =>
            HttpRequesterRawResponse.Json("wire boom\r\nsecond", 500, "Internal Server Error"));
        using var requester = new HttpRequesterSubject(server.BaseUrl);

        var exception = await Assert.ThrowsAsync<FzLib.Web.HttpStatusCodeException>(
            () => requester.GetObjectAsync("fail", WebTestJson.Dto).WaitAsync(TimeSpan.FromSeconds(10)));

        Assert.Equal(System.Net.HttpStatusCode.InternalServerError, exception.StatusCode);
        Assert.Contains("wire boom", exception.Message);
        Assert.Contains("/fail", exception.Message);
    }
}
