using System.Net;
using FzLib.Web;
using Xunit;

namespace FzLib.Tests.Web;

public class ServiceResultTests
{
    [Fact]
    public void Success_ReturnsSuccessResultWithOkStatusCode()
    {
        ServiceResult result = ServiceResult.Success();

        Assert.True(result.IsSuccess);
        Assert.Equal(HttpStatusCode.OK, result.StatusCode);
        Assert.Null(result.Message);
    }

    [Fact]
    public void Failure_ReturnsFailureResultWithMessageAndStatusCode()
    {
        ServiceResult result = ServiceResult.Failure("failed", HttpStatusCode.BadRequest);

        Assert.False(result.IsSuccess);
        Assert.Equal("failed", result.Message);
        Assert.Equal(HttpStatusCode.BadRequest, result.StatusCode);
    }

    [Fact]
    public void GenericSuccess_ReturnsValueAndSuccessState()
    {
        ServiceResult<string> result = ServiceResult<string>.Success("payload");

        Assert.True(result.IsSuccess);
        Assert.Equal(HttpStatusCode.OK, result.StatusCode);
        Assert.Equal("payload", result.Value);
        Assert.Null(result.Message);
    }

    [Fact]
    public void GenericSuccess_WithNullReferenceValue_ReturnsSuccess()
    {
        ServiceResult<string> result = ServiceResult<string>.Success(null);

        Assert.True(result.IsSuccess);
        Assert.Null(result.Value);
    }

    [Fact]
    public void GenericFailure_WithValueType_ReturnsFailureStateAndDefaultValue()
    {
        ServiceResult<int> result = ServiceResult<int>.Failure("nope", HttpStatusCode.InternalServerError);

        Assert.False(result.IsSuccess);
        Assert.Equal("nope", result.Message);
        Assert.Equal(HttpStatusCode.InternalServerError, result.StatusCode);
        Assert.Equal(0, result.Value);
    }

    [Fact]
    public void GenericFailure_WithReferenceType_ReturnsFailureStateAndNullValue()
    {
        ServiceResult<string> result = ServiceResult<string>.Failure("nope", HttpStatusCode.NotFound);

        Assert.False(result.IsSuccess);
        Assert.Equal("nope", result.Message);
        Assert.Equal(HttpStatusCode.NotFound, result.StatusCode);
        Assert.Null(result.Value);
    }

    [Fact]
    public void ImplicitConversion_FromValueType_ReturnsSuccess()
    {
        ServiceResult<int> result = 42;

        Assert.True(result.IsSuccess);
        Assert.Equal(HttpStatusCode.OK, result.StatusCode);
        Assert.Equal(42, result.Value);
    }

    [Fact]
    public void ImplicitConversion_FromReferenceType_ReturnsSuccess()
    {
        ServiceResult<string> result = "hello";

        Assert.True(result.IsSuccess);
        Assert.Equal("hello", result.Value);
    }
}
