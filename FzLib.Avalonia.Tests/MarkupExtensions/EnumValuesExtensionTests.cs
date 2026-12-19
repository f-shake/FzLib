using FzLib.Avalonia.MarkupExtensions;
using Xunit;

namespace FzLib.Avalonia.Tests.MarkupExtensions;

public class EnumValuesExtensionTests
{
    private enum SampleEnum
    {
        Negative = -1,
        Zero = 0,
        Five = 5
    }

    private enum ByteEnum : byte
    {
        A = 0,
        B = 200
    }

    [Fact]
    public void NonGeneric_With_Constructor_Type_Should_Return_List_Of_Values()
    {
        var extension = new EnumValuesExtension(typeof(SampleEnum));
        var result = Assert.IsType<List<object>>(extension.ProvideValue(null));
        Assert.Equal(Enum.GetValues<SampleEnum>().Cast<object>(), result);
        Assert.All(result, value => Assert.IsType<SampleEnum>(value));
    }

    [Fact]
    public void NonGeneric_With_Property_Should_Return_List_Of_Values()
    {
        var extension = new EnumValuesExtension { EnumType = typeof(SampleEnum) };
        var result = Assert.IsType<List<object>>(extension.ProvideValue(null));
        Assert.Equal(Enum.GetValues<SampleEnum>().Cast<object>(), result);
    }

    [Fact]
    public void NonGeneric_With_Byte_Enum_Should_Return_Boxed_Enum_Values()
    {
        var extension = new EnumValuesExtension(typeof(ByteEnum));
        var result = Assert.IsType<List<object>>(extension.ProvideValue(null));
        Assert.Equal(Enum.GetValues<ByteEnum>().Cast<object>(), result);
        Assert.All(result, value => Assert.IsType<ByteEnum>(value));
    }

    [Fact]
    public void NonGeneric_Without_EnumType_Should_Throw_ArgumentException()
    {
        var extension = new EnumValuesExtension();
        Assert.Throws<ArgumentException>(() => extension.ProvideValue(null));
    }

    [Fact]
    public void NonGeneric_With_Non_Enum_Type_Should_Throw_ArgumentException()
    {
        var extension = new EnumValuesExtension(typeof(string));
        Assert.Throws<ArgumentException>(() => extension.ProvideValue(null));
    }

    [Fact]
    public void Generic_Should_Return_Typed_Array()
    {
        var extension = new EnumValuesExtension<SampleEnum>();
        var result = Assert.IsType<SampleEnum[]>(extension.ProvideValue(null));
        Assert.Equal(Enum.GetValues<SampleEnum>(), result);
    }

    [Fact]
    public void Generic_With_Byte_Enum_Should_Return_Typed_Array()
    {
        var extension = new EnumValuesExtension<ByteEnum>();
        var result = Assert.IsType<ByteEnum[]>(extension.ProvideValue(null));
        Assert.Equal(Enum.GetValues<ByteEnum>(), result);
    }
}
