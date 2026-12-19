using System.Buffers;
using System.ComponentModel;
using System.Text;
using System.Text.Json;
using FzLib.Text;
using Xunit;

namespace FzLib.Tests.Text;

public class EditableStringTests
{
    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions();
        options.Converters.Add(new EditableString.JsonConverter());
        return options;
    }

    [Fact]
    public void Constructor_WithValue_Should_SetValue()
    {
        Assert.Equal("abc", new EditableString("abc").Value);
    }

    [Fact]
    public void Constructor_WithoutValue_Should_SetNull()
    {
        Assert.Null(new EditableString().Value);
    }

    [Fact]
    public void Value_Should_RaisePropertyChanged_WhenChanged()
    {
        var item = new EditableString("old");
        var events = new List<PropertyChangedEventArgs>();
        object sender = null;
        item.PropertyChanged += (s, e) =>
        {
            sender = s;
            events.Add(e);
        };

        item.Value = "new";

        Assert.Single(events);
        Assert.Equal(nameof(EditableString.Value), events[0].PropertyName);
        Assert.Same(item, sender);
        Assert.Equal("new", item.Value);
    }

    [Fact]
    public void Value_SetToSameValue_Should_NotRaisePropertyChanged()
    {
        var item = new EditableString("same");
        int count = 0;
        item.PropertyChanged += (s, e) => count++;

        item.Value = "same";

        Assert.Equal(0, count);
    }

    [Fact]
    public void Value_SetToNull_Should_RaisePropertyChanged()
    {
        var item = new EditableString("a");
        var names = new List<string>();
        item.PropertyChanged += (s, e) => names.Add(e.PropertyName);

        item.Value = null;

        Assert.Equal(new[] { "Value" }, names);
        Assert.Null(item.Value);
    }

    [Fact]
    public void ImplicitConversion_FromString_Should_CreateInstance()
    {
        EditableString item = "hello";
        Assert.NotNull(item);
        Assert.Equal("hello", item.Value);
    }

    [Fact]
    public void ImplicitConversion_FromNullString_Should_CreateInstanceWithNullValue()
    {
        EditableString item = (string)null;
        Assert.NotNull(item);
        Assert.Null(item.Value);
    }

    [Fact]
    public void ImplicitConversion_ToString_Should_ReturnValue()
    {
        string text = new EditableString("hello");
        Assert.Equal("hello", text);
    }

    [Fact]
    public void ImplicitConversion_FromNullInstance_ToString_Should_ReturnNull()
    {
        EditableString item = null;
        string text = item;
        Assert.Null(text);
    }

    [Fact]
    public void ToString_Should_ReturnValue()
    {
        Assert.Equal("hello", new EditableString("hello").ToString());
    }

    [Fact]
    public void ToString_WithNullValue_Should_ReturnEmptyString()
    {
        Assert.Equal(string.Empty, new EditableString().ToString());
    }

    [Fact]
    public void JsonConverter_Should_SerializeAndDeserializeString()
    {
        var options = CreateJsonOptions();

        string json = JsonSerializer.Serialize(new EditableString("hello"), options);
        Assert.Equal("\"hello\"", json);

        var value = JsonSerializer.Deserialize<EditableString>(json, options);
        Assert.NotNull(value);
        Assert.Equal("hello", value.Value);
    }

    [Fact]
    public void JsonConverter_Should_WriteNullValueAsJsonNull()
    {
        var options = CreateJsonOptions();
        Assert.Equal("null", JsonSerializer.Serialize(new EditableString(null), options));
    }

    [Fact]
    public void JsonConverter_Should_ReadJsonNullAsNull()
    {
        var options = CreateJsonOptions();
        Assert.Null(JsonSerializer.Deserialize<EditableString>("null", options));
    }

    [Fact]
    public void JsonConverter_Should_ThrowJsonException_ForNumberToken()
    {
        var options = CreateJsonOptions();
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<EditableString>("123", options));
    }

    [Fact]
    public void JsonConverter_Should_ThrowJsonException_ForObjectToken()
    {
        var options = CreateJsonOptions();
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<EditableString>("{}", options));
    }

    [Fact]
    public void JsonConverter_Read_WithNullToken_Should_ReturnNull()
    {
        var converter = new EditableString.JsonConverter();
        var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes("null"));
        reader.Read();

        var result = converter.Read(ref reader, typeof(EditableString), new JsonSerializerOptions());

        Assert.Null(result);
    }

    [Fact]
    public void JsonConverter_Write_WithNullInstance_Should_WriteNull()
    {
        var converter = new EditableString.JsonConverter();
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            converter.Write(writer, null, new JsonSerializerOptions());
            writer.Flush();
        }

        Assert.Equal("null", Encoding.UTF8.GetString(buffer.WrittenSpan));
    }

    [Fact]
    public void JsonConverter_Should_WorkAsPropertyConverter()
    {
        var options = CreateJsonOptions();

        string json = JsonSerializer.Serialize(new Holder { Text = new EditableString("abc") }, options);
        Assert.Equal("{\"Text\":\"abc\"}", json);

        var holder = JsonSerializer.Deserialize<Holder>(json, options);
        Assert.NotNull(holder.Text);
        Assert.Equal("abc", holder.Text.Value);
    }

    private sealed class Holder
    {
        public EditableString Text { get; set; }
    }
}
