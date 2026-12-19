using System.Globalization;
using Avalonia.Platform.Storage;
using FzLib.Avalonia.Converters;
using Xunit;

namespace FzLib.Avalonia.Tests.Converters;

public class FilePickerFilterConverterTests
{
    private static FilePickerFileType CreateFilter()
    {
        return new FilePickerFileType("Images")
        {
            Patterns = ["*.jpg", "*.png"],
            MimeTypes = ["image/jpeg", "image/png"],
            AppleUniformTypeIdentifiers = ["public.jpeg", "public.png"]
        };
    }

    [Fact]
    public void Convert_Null_Should_Return_Null()
    {
        var converter = new FilePickerFilterConverter();
        Assert.Null(converter.Convert(null, typeof(string), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Convert_List_Should_Join_Filters_With_Pipe()
    {
        var converter = new FilePickerFilterConverter();
        var filters = new List<FilePickerFileType>
        {
            CreateFilter(),
            new("Text") { Patterns = ["*.txt"], MimeTypes = ["text/plain"], AppleUniformTypeIdentifiers = ["public.plain-text"] }
        };

        var result = Assert.IsType<string>(
            converter.Convert(filters, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.Equal(
            "Images;*.jpg,*.png;image/jpeg,image/png;public.jpeg,public.png|Text;*.txt;text/plain;public.plain-text",
            result);
    }

    [Fact]
    public void Convert_Empty_List_Should_Return_Empty_String()
    {
        var converter = new FilePickerFilterConverter();
        Assert.Equal("", converter.Convert(new List<FilePickerFileType>(), typeof(string), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Convert_Filter_With_Empty_Collections_Should_Work()
    {
        var converter = new FilePickerFilterConverter();
        var filters = new List<FilePickerFileType>
        {
            new("Empty") { Patterns = [], MimeTypes = [], AppleUniformTypeIdentifiers = [] }
        };
        Assert.Equal("Empty;;;", converter.Convert(filters, typeof(string), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Convert_With_Non_List_Value_Should_Throw()
    {
        var converter = new FilePickerFilterConverter();
        Assert.Throws<Exception>(() =>
            converter.Convert(new[] { CreateFilter() }, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.Throws<Exception>(() =>
            converter.Convert(CreateFilter(), typeof(string), null, CultureInfo.InvariantCulture));
        Assert.Throws<Exception>(() =>
            converter.Convert("Images;*.png;;", typeof(string), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void ConvertBack_With_String_Should_Parse_Filter_List()
    {
        var converter = new FilePickerFilterConverter();
        var result = Assert.IsType<List<FilePickerFileType>>(
            converter.ConvertBack(
                "Images;*.jpg,*.png;image/jpeg;public.jpeg|Text;*.txt;text/plain;public.plain-text",
                typeof(List<FilePickerFileType>), null, CultureInfo.InvariantCulture));

        Assert.Equal(2, result.Count);
        Assert.Equal("Images", result[0].Name);
        Assert.Equal(new[] { "*.jpg", "*.png" }, result[0].Patterns);
        Assert.Equal(new[] { "image/jpeg" }, result[0].MimeTypes);
        Assert.Equal(new[] { "public.jpeg" }, result[0].AppleUniformTypeIdentifiers);
        Assert.Equal("Text", result[1].Name);
        Assert.Equal(new[] { "*.txt" }, result[1].Patterns);
    }

    [Fact]
    public void ConvertBack_With_Parameter_Should_Override_Value()
    {
        var converter = new FilePickerFilterConverter();
        var parameterResult = Assert.IsType<List<FilePickerFileType>>(
            converter.ConvertBack(null, typeof(List<FilePickerFileType>), "Images;*.png;;", CultureInfo.InvariantCulture));
        Assert.Single(parameterResult);
        Assert.Equal("Images", parameterResult[0].Name);

        var valueResult = Assert.IsType<List<FilePickerFileType>>(
            converter.ConvertBack("Text;*.txt;;", typeof(List<FilePickerFileType>), 123, CultureInfo.InvariantCulture));
        Assert.Single(valueResult);
        Assert.Equal("Text", valueResult[0].Name);
    }

    [Fact]
    public void ConvertBack_With_Null_Should_Return_Null()
    {
        var converter = new FilePickerFilterConverter();
        Assert.Null(converter.ConvertBack(null, typeof(List<FilePickerFileType>), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void ConvertBack_With_Non_String_Should_Throw()
    {
        var converter = new FilePickerFilterConverter();
        Assert.Throws<Exception>(() =>
            converter.ConvertBack(123, typeof(List<FilePickerFileType>), null, CultureInfo.InvariantCulture));
        Assert.Throws<Exception>(() =>
            converter.ConvertBack(CreateFilter(), typeof(List<FilePickerFileType>), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void ConvertBack_With_Invalid_String_Should_Throw()
    {
        var converter = new FilePickerFilterConverter();
        Assert.Throws<Exception>(() =>
            converter.ConvertBack("", typeof(List<FilePickerFileType>), null, CultureInfo.InvariantCulture));
        Assert.Throws<Exception>(() =>
            converter.ConvertBack("A;*.a;m", typeof(List<FilePickerFileType>), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Filter2String_Should_Format_All_Four_Parts()
    {
        Assert.Equal(
            "Images;*.jpg,*.png;image/jpeg,image/png;public.jpeg,public.png",
            FilePickerFilterConverter.Filter2String(CreateFilter()));
    }

    [Fact]
    public void String2Filter_Should_Parse_All_Four_Parts()
    {
        var filter = FilePickerFilterConverter.String2Filter("Images;*.jpg,*.png;image/jpeg,image/png;public.jpeg,public.png");
        Assert.Equal("Images", filter.Name);
        Assert.Equal(new[] { "*.jpg", "*.png" }, filter.Patterns);
        Assert.Equal(new[] { "image/jpeg", "image/png" }, filter.MimeTypes);
        Assert.Equal(new[] { "public.jpeg", "public.png" }, filter.AppleUniformTypeIdentifiers);
    }

    [Fact]
    public void String2Filter_Should_Remove_Empty_Entries()
    {
        var filter = FilePickerFilterConverter.String2Filter("Images;;;");
        Assert.Empty(filter.Patterns);
        Assert.Empty(filter.MimeTypes);
        Assert.Empty(filter.AppleUniformTypeIdentifiers);

        filter = FilePickerFilterConverter.String2Filter("Images;*.png,,*.jpg;;");
        Assert.Equal(new[] { "*.png", "*.jpg" }, filter.Patterns);
    }

    [Fact]
    public void String2Filter_With_Wrong_Part_Count_Should_Throw()
    {
        Assert.Throws<Exception>(() => FilePickerFilterConverter.String2Filter("Images;*.png"));
        Assert.Throws<Exception>(() => FilePickerFilterConverter.String2Filter(""));
    }

    [Fact]
    public void String2FilterList_Should_Split_By_Pipe()
    {
        var filters = FilePickerFilterConverter.String2FilterList("Images;*.png;;|Text;*.txt;;");
        Assert.Equal(2, filters.Count);
        Assert.Equal("Images", filters[0].Name);
        Assert.Equal("Text", filters[1].Name);
    }

    [Fact]
    public void Round_Trip_Should_Preserve_Filter()
    {
        var original = CreateFilter();
        var roundTripped = FilePickerFilterConverter.String2FilterList(
            FilePickerFilterConverter.Filter2String(original));
        Assert.Single(roundTripped);
        Assert.Equal(original.Name, roundTripped[0].Name);
        Assert.Equal(original.Patterns, roundTripped[0].Patterns);
        Assert.Equal(original.MimeTypes, roundTripped[0].MimeTypes);
        Assert.Equal(original.AppleUniformTypeIdentifiers, roundTripped[0].AppleUniformTypeIdentifiers);
    }

    [Fact]
    public void Filter2String_With_Null_Collections_Should_Treat_As_Empty()
    {
        Assert.Equal(
            "Images;;image/jpeg;public.jpeg",
            FilePickerFilterConverter.Filter2String(new FilePickerFileType("Images") { Patterns = null, MimeTypes = ["image/jpeg"], AppleUniformTypeIdentifiers = ["public.jpeg"] }));
        Assert.Equal(
            "Images;*.png;;public.jpeg",
            FilePickerFilterConverter.Filter2String(new FilePickerFileType("Images") { Patterns = ["*.png"], MimeTypes = null, AppleUniformTypeIdentifiers = ["public.jpeg"] }));
        Assert.Equal(
            "Images;*.png;image/png;",
            FilePickerFilterConverter.Filter2String(new FilePickerFileType("Images") { Patterns = ["*.png"], MimeTypes = ["image/png"], AppleUniformTypeIdentifiers = null }));
    }
}
