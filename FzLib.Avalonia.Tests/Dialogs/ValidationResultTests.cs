using FzLib.Avalonia.Dialogs;
using Xunit;

namespace FzLib.Avalonia.Tests.Dialogs;

public class ValidationResultTests
{
    [Fact]
    public void Valid_ShouldReturnAValidResultWithNoErrorMessage()
    {
        ValidationResult result = ValidationResult.Valid();

        Assert.True(result.IsValid);
        Assert.Null(result.ErrorMessage);
    }

    [Fact]
    public void Error_ShouldReturnAnInvalidResultWithTheGivenMessage()
    {
        ValidationResult result = ValidationResult.Error("输入不合法");

        Assert.False(result.IsValid);
        Assert.Equal("输入不合法", result.ErrorMessage);
    }

    [Fact]
    public void Error_WithNullMessage_ShouldKeepNull()
    {
        ValidationResult result = ValidationResult.Error(null);

        Assert.False(result.IsValid);
        Assert.Null(result.ErrorMessage);
    }

    [Fact]
    public void FactoryMethods_ShouldReturnNewInstances()
    {
        Assert.NotSame(ValidationResult.Valid(), ValidationResult.Valid());
        Assert.NotSame(ValidationResult.Error("x"), ValidationResult.Error("x"));
        Assert.NotSame(ValidationResult.Valid(), ValidationResult.Error("x"));
    }
}
