using System.Net;
using FzLib.Web;
using Xunit;

namespace FzLib.Tests.Web;

public class HttpStatusCodeExceptionTests
{
    [Fact]
    public void Constructor_SetsMessageAndStatusCode()
    {
        var exception = new HttpStatusCodeException("message", HttpStatusCode.BadRequest);

        Assert.Equal("message", exception.Message);
        Assert.Equal(HttpStatusCode.BadRequest, exception.StatusCode);
        Assert.Null(exception.InnerException);
    }

    [Fact]
    public void Constructor_WithInnerException_SetsInnerExceptionAndStatusCode()
    {
        var inner = new InvalidOperationException("inner");

        var exception = new HttpStatusCodeException("message", HttpStatusCode.InternalServerError, inner);

        Assert.Equal("message", exception.Message);
        Assert.Same(inner, exception.InnerException);
        Assert.Equal(HttpStatusCode.InternalServerError, exception.StatusCode);
    }

    [Fact]
    public void StatusCode_CanBeSet()
    {
        var exception = new HttpStatusCodeException("message", HttpStatusCode.NotFound);

        exception.StatusCode = HttpStatusCode.ServiceUnavailable;

        Assert.Equal(HttpStatusCode.ServiceUnavailable, exception.StatusCode);
    }
}
