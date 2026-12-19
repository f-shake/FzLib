using System.ComponentModel;
using System.Globalization;
using Avalonia;
using FzLib.Avalonia.Converters;
using Xunit;
using Presets = FzLib.Avalonia.Converters.Converters;

namespace FzLib.Avalonia.Tests.Converters;

public class DescriptionConverterTests
{
    private enum SampleEnum
    {
        [Description("第一个")]
        First,

        [Description("第二个")]
        Second,

        Third
    }

    [Fact]
    public void Generic_Convert_Should_Return_Description()
    {
        var converter = new DescriptionConverter<SampleEnum>();
        Assert.Equal("第一个", converter.Convert(SampleEnum.First, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.Equal("第二个", converter.Convert(SampleEnum.Second, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.Equal("Third", converter.Convert(SampleEnum.Third, typeof(string), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Generic_Convert_With_Null_Should_Return_UnsetValue()
    {
        var converter = new DescriptionConverter<SampleEnum>();
        Assert.Same(AvaloniaProperty.UnsetValue, converter.Convert(null, typeof(string), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Generic_ConvertBack_Should_Pass_Value_Through()
    {
        var converter = new DescriptionConverter<SampleEnum>();
        Assert.Equal(SampleEnum.Second, converter.ConvertBack(SampleEnum.Second, typeof(SampleEnum), null, CultureInfo.InvariantCulture));
        Assert.Null(converter.ConvertBack(null, typeof(SampleEnum), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void NonGeneric_Convert_Should_Return_Description()
    {
        var converter = new DescriptionConverter();
        Assert.Equal("第一个", converter.Convert(SampleEnum.First, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.Equal("Third", converter.Convert(SampleEnum.Third, typeof(string), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void NonGeneric_Convert_With_Null_Should_Return_UnsetValue()
    {
        var converter = new DescriptionConverter();
        Assert.Same(AvaloniaProperty.UnsetValue, converter.Convert(null, typeof(string), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void NonGeneric_ConvertBack_Should_Pass_Value_Through()
    {
        var converter = new DescriptionConverter();
        Assert.Equal(SampleEnum.Second, converter.ConvertBack(SampleEnum.Second, typeof(SampleEnum), null, CultureInfo.InvariantCulture));
        Assert.Null(converter.ConvertBack(null, typeof(SampleEnum), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Static_GetDescription_With_Object_Should_Work()
    {
        Assert.Equal("第二个", DescriptionConverter.GetDescription((object)SampleEnum.Second));
        Assert.Equal("Third", DescriptionConverter.GetDescription((object)SampleEnum.Third));
        Assert.Equal("abc", DescriptionConverter.GetDescription("abc"));
    }

    [Fact]
    public void Static_GetDescription_With_Generic_Should_Work()
    {
        Assert.Equal("第一个", DescriptionConverter.GetDescription(SampleEnum.First));
        Assert.Equal("Third", DescriptionConverter.GetDescription(SampleEnum.Third));
    }

    [Fact]
    public void Static_GetDescription_Should_Read_ComparisonOperator_Attributes()
    {
        Assert.Equal("大于", DescriptionConverter.GetDescription(ComparisonOperator.GreaterThan));
        Assert.Equal("小于等于", DescriptionConverter.GetDescription(ComparisonOperator.LessThanOrEqual));
        Assert.Equal("不等于", DescriptionConverter.GetDescription(ComparisonOperator.NotEqual));
    }

    [Fact]
    public void Undefined_Enum_Value_Should_Fall_Back_To_Numeric_Name()
    {
        Assert.Equal("99", DescriptionConverter.GetDescription((SampleEnum)99));
    }

    [Fact]
    public void Preset_Description_Should_Use_NonGeneric_Converter()
    {
        Assert.Equal("等于", Presets.Description.Convert(ComparisonOperator.Equal, typeof(string), null, CultureInfo.InvariantCulture));
    }
}
