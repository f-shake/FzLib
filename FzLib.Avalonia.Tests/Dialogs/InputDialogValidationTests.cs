using System;
using System.Globalization;
using System.Reflection;
using Avalonia.Headless.XUnit;
using FzLib.Avalonia.Dialogs;
using Xunit;

namespace FzLib.Avalonia.Tests.Dialogs;

public class InputDialogValidationTests
{
    [Fact]
    public void NotNullValidation_ShouldRejectBlankText()
    {
        Func<string, ValidationResult> validation = GetNotNullValidation();

        foreach (string text in new[] { null, "", "   ", "\t\n" })
        {
            ValidationResult result = validation(text);
            Assert.False(result.IsValid);
            Assert.Equal("输入为空", result.ErrorMessage);
        }
    }

    [Fact]
    public void NotNullValidation_ShouldAcceptNonBlankText()
    {
        Func<string, ValidationResult> validation = GetNotNullValidation();

        ValidationResult result = validation("hello");

        Assert.True(result.IsValid);
        Assert.Null(result.ErrorMessage);
    }

    [Fact]
    public void GetNumberValidation_ForInt_ShouldAcceptIntegersOnly()
    {
        Func<string, ValidationResult> validation = GetNumberValidation(typeof(int));

        Assert.True(validation("42").IsValid);
        Assert.True(validation("-42").IsValid);
        Assert.True(validation("0").IsValid);

        foreach (string text in new[] { "abc", "1.5", "", "1,000" })
        {
            ValidationResult result = validation(text);
            Assert.False(result.IsValid);
            Assert.Equal("无法转为数字", result.ErrorMessage);
        }
    }

    [Fact]
    public void GetNumberValidation_ForDouble_ShouldUseInvariantCulture()
    {
        Func<string, ValidationResult> validation = GetNumberValidation(typeof(double));
        CultureInfo originalCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");

            Assert.True(validation("1.5").IsValid);
            Assert.True(validation("-2.25").IsValid);
            Assert.False(validation("abc").IsValid);
            Assert.False(validation("1.2.3").IsValid);
            Assert.False(validation("").IsValid);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Fact]
    public void GetNumberValidation_ForDecimal_ShouldAcceptInvariantDecimalsAndRejectMalformedText()
    {
        Func<string, ValidationResult> validation = GetNumberValidation(typeof(decimal));

        Assert.True(validation("123.45").IsValid);
        Assert.False(validation("123.4.5").IsValid);
        Assert.False(validation("abc").IsValid);
        Assert.False(validation("").IsValid);
    }

    [AvaloniaFact]
    public void Constructor_ShouldStartWithPrimaryButtonEnabledAndSetTitle()
    {
        InputDialog dialog = new InputDialog("输入", "请输入内容");

        Assert.Equal("输入", dialog.Title);
        Assert.True(dialog.IsPrimaryButtonEnabled);
        Assert.NotNull(dialog.Content);
    }

    [AvaloniaFact]
    public void Constructor_WithNullValidations_ShouldNotThrow()
    {
        InputDialog dialog = new InputDialog("输入", "请输入内容", defaultText: "默认", validations: null);

        Assert.True(dialog.IsPrimaryButtonEnabled);
        Assert.NotNull(dialog.Content);
    }

    private static Func<string, ValidationResult> GetNotNullValidation()
    {
        FieldInfo field = typeof(InputDialog).GetField("NotNullValidation",
            BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(field);
        return Assert.IsType<Func<string, ValidationResult>>(field.GetValue(null));
    }

    private static Func<string, ValidationResult> GetNumberValidation(Type numberType)
    {
        MethodInfo method = typeof(InputDialog).GetMethod("GetNumberValidation",
            BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(method);
        return Assert.IsType<Func<string, ValidationResult>>(
            method.MakeGenericMethod(numberType).Invoke(null, null));
    }
}
