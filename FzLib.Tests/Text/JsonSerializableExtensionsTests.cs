using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using FzLib.Text;
using Xunit;

namespace FzLib.Tests.Text;

public class JsonTestPayload
{
    public string Name { get; set; }
    public int Number { get; set; }
    public string Optional { get; set; }
}

[JsonSerializable(typeof(JsonTestPayload))]
[JsonSerializable(typeof(double))]
public partial class JsonTestSerializerContext : JsonSerializerContext
{
    static JsonTestSerializerContext()
    {
        Instance = new JsonTestSerializerContext(JsonSerializableExtensions.GetJsonSerializerOptions());
    }

    public static JsonTestSerializerContext Instance { get; }
}

public class JsonTestFileFactory : IJsonFileSerializableFactory
{
    public JsonSerializerContext Context => JsonTestSerializerContext.Instance;

    public string FileName { get; set; }
}

public class JsonSerializableExtensionsTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    private const string ValidJson = "{\"Name\":\"测试\",\"Number\":7}";

    [Fact]
    public void GetJsonSerializerOptions_Defaults_Should_MatchExpectedValues()
    {
        var options = JsonSerializableExtensions.GetJsonSerializerOptions();

        Assert.True(options.WriteIndented);
        Assert.True(options.PropertyNameCaseInsensitive);
        Assert.Equal(JsonIgnoreCondition.WhenWritingNull, options.DefaultIgnoreCondition);
        Assert.Equal(JsonNumberHandling.AllowNamedFloatingPointLiterals, options.NumberHandling);
        Assert.NotNull(options.Encoder);
        Assert.Equal("中文", options.Encoder.Encode("中文"));
        Assert.Empty(options.Converters);
    }

    [Fact]
    public void GetJsonSerializerOptions_Should_ApplyCustomParameters()
    {
        var converter1 = new EditableString.JsonConverter();
        var converter2 = new EditableString.JsonConverter();
        var options = JsonSerializableExtensions.GetJsonSerializerOptions(
            writeIndented: false,
            propertyNameCaseInsensitive: false,
            ignoreCondition: JsonIgnoreCondition.WhenWritingDefault,
            numberHandling: JsonNumberHandling.Strict,
            unicodeRanges: UnicodeRanges.BasicLatin,
            converters: new JsonConverter[] { converter1, converter2 });

        Assert.False(options.WriteIndented);
        Assert.False(options.PropertyNameCaseInsensitive);
        Assert.Equal(JsonIgnoreCondition.WhenWritingDefault, options.DefaultIgnoreCondition);
        Assert.Equal(JsonNumberHandling.Strict, options.NumberHandling);
        Assert.Equal(2, options.Converters.Count);
        Assert.Same(converter1, options.Converters[0]);
        Assert.Same(converter2, options.Converters[1]);
        Assert.DoesNotContain("中", options.Encoder.Encode("中"));
    }

    [Fact]
    public void ToJson_Should_SerializeUsingContextOptions()
    {
        var factory = new JsonTestFileFactory();

        string json = factory.ToJson(new JsonTestPayload { Name = "中文", Number = 42 });

        Assert.Contains("中文", json);
        Assert.Contains("\"Number\": 42", json);
        Assert.DoesNotContain("Optional", json);
    }

    [Fact]
    public void ToJson_WithNamedFloatingPointSpecialValues_Should_UseStringLiterals()
    {
        var factory = new JsonTestFileFactory();

        Assert.Equal("\"NaN\"", factory.ToJson(double.NaN));
        Assert.Equal("\"Infinity\"", factory.ToJson(double.PositiveInfinity));
        Assert.Equal("\"-Infinity\"", factory.ToJson(double.NegativeInfinity));
    }

    [Fact]
    public void FromJson_Should_DeserializeAndBeCaseInsensitive()
    {
        var factory = new JsonTestFileFactory();

        var payload = factory.FromJson<JsonTestPayload>("{\"name\":\"abc\",\"number\":5}");

        Assert.Equal("abc", payload.Name);
        Assert.Equal(5, payload.Number);
    }

    [Fact]
    public void FromJson_WithNullFactory_Should_ThrowArgumentNullException()
    {
        IJsonSerializableFactory factory = null;
        Assert.Throws<ArgumentNullException>(() => factory.FromJson<JsonTestPayload>(ValidJson));
    }

    [Fact]
    public void FromJson_WithNullJson_Should_ThrowArgumentNullException()
    {
        var factory = new JsonTestFileFactory();
        Assert.Throws<ArgumentNullException>(() => factory.FromJson<JsonTestPayload>(null));
    }

    [Fact]
    public void FromJson_WithWhitespaceJson_Should_ThrowArgumentException()
    {
        var factory = new JsonTestFileFactory();
        Assert.Throws<ArgumentException>(() => factory.FromJson<JsonTestPayload>("   "));
    }

    [Fact]
    public void FromJson_WithInvalidJson_Should_ThrowJsonException()
    {
        var factory = new JsonTestFileFactory();
        Assert.Throws<JsonException>(() => factory.FromJson<JsonTestPayload>("{invalid}"));
    }

    [Fact]
    public void ToJson_WithNullFactory_Should_ThrowArgumentNullException()
    {
        IJsonSerializableFactory factory = null;
        Assert.Throws<ArgumentNullException>(() => factory.ToJson(new JsonTestPayload()));
    }

    [Fact]
    public void ToJson_WithNullObject_Should_ThrowArgumentNullException()
    {
        var factory = new JsonTestFileFactory();
        Assert.Throws<ArgumentNullException>(() => factory.ToJson<JsonTestPayload>(null));
    }

    [Fact]
    public void SaveJsonFile_And_LoadJsonFile_Should_RoundTrip()
    {
        using var directory = new TempDirectory();
        var factory = new JsonTestFileFactory { FileName = Path.Combine(directory.Path, "payload.json") };
        var payload = new JsonTestPayload { Name = "文件", Number = 123 };

        factory.SaveJsonFile(payload);

        Assert.True(File.Exists(factory.FileName));
        Assert.Contains("文件", File.ReadAllText(factory.FileName));

        var loaded = factory.LoadJsonFile<JsonTestPayload>();
        Assert.Equal("文件", loaded.Name);
        Assert.Equal(123, loaded.Number);
    }

    [Fact]
    public void LoadJsonFile_WithMissingFile_Should_ThrowFileNotFoundException()
    {
        using var directory = new TempDirectory();
        var factory = new JsonTestFileFactory { FileName = Path.Combine(directory.Path, "missing.json") };

        var exception = Assert.Throws<FileNotFoundException>(() => factory.LoadJsonFile<JsonTestPayload>());
        Assert.Contains(factory.FileName, exception.Message);
    }

    [Fact]
    public void LoadJsonFile_WithMissingFile_Should_SetExceptionFileName()
    {
        using var directory = new TempDirectory();
        var factory = new JsonTestFileFactory { FileName = Path.Combine(directory.Path, "missing.json") };

        var exception = Assert.Throws<FileNotFoundException>(() => factory.LoadJsonFile<JsonTestPayload>());
        Assert.Equal(factory.FileName, exception.FileName);
    }

    [Fact]
    public void LoadJsonFile_WithNullFileName_Should_ThrowArgumentNullException()
    {
        var factory = new JsonTestFileFactory { FileName = null };
        Assert.Throws<ArgumentNullException>(() => factory.LoadJsonFile<JsonTestPayload>());
        Assert.Throws<ArgumentNullException>(() => factory.LoadJsonFile(() => new JsonTestPayload()));
    }

    [Fact]
    public void LoadJsonFile_WithBlankFileName_Should_ThrowArgumentException()
    {
        var factory = new JsonTestFileFactory { FileName = "  " };
        Assert.Throws<ArgumentException>(() => factory.LoadJsonFile<JsonTestPayload>());
    }

    [Fact]
    public void LoadJsonFile_WithDefaultValueAndMissingFile_Should_ReturnDefaultValue()
    {
        using var directory = new TempDirectory();
        var factory = new JsonTestFileFactory { FileName = Path.Combine(directory.Path, "missing.json") };

        var result = factory.LoadJsonFile(() => new JsonTestPayload { Name = "默认", Number = -1 });

        Assert.Equal("默认", result.Name);
        Assert.Equal(-1, result.Number);
        Assert.False(File.Exists(factory.FileName));
    }

    [Fact]
    public void LoadJsonFile_WithDefaultValueAndExistingFile_Should_LoadFile()
    {
        using var directory = new TempDirectory();
        var factory = new JsonTestFileFactory { FileName = Path.Combine(directory.Path, "payload.json") };
        factory.SaveJsonFile(new JsonTestPayload { Name = "文件", Number = 1 });

        var result = factory.LoadJsonFile(() => new JsonTestPayload { Name = "默认", Number = 2 });

        Assert.Equal("文件", result.Name);
        Assert.Equal(1, result.Number);
    }

    [Fact]
    public void LoadJsonFile_WithBlankFileContent_Should_ThrowArgumentException()
    {
        using var directory = new TempDirectory();
        var factory = new JsonTestFileFactory { FileName = Path.Combine(directory.Path, "blank.json") };
        File.WriteAllText(factory.FileName, "   ");

        Assert.Throws<ArgumentException>(() => factory.LoadJsonFile<JsonTestPayload>());
    }

    [Fact]
    public void SaveJsonFile_WithNullObject_Should_ThrowArgumentNullException()
    {
        using var directory = new TempDirectory();
        var factory = new JsonTestFileFactory { FileName = Path.Combine(directory.Path, "payload.json") };

        Assert.Throws<ArgumentNullException>(() => factory.SaveJsonFile<JsonTestPayload>(null));
        Assert.False(File.Exists(factory.FileName));
    }

    [Fact]
    public void SaveJsonFile_WithNullFileName_Should_ThrowArgumentNullException()
    {
        var factory = new JsonTestFileFactory { FileName = null };
        Assert.Throws<ArgumentNullException>(() => factory.SaveJsonFile(new JsonTestPayload()));
    }

    [Fact]
    public void FileOperations_WithNullFactory_Should_ThrowArgumentNullException()
    {
        IJsonFileSerializableFactory factory = null;
        Assert.Throws<ArgumentNullException>(() => factory.LoadJsonFile<JsonTestPayload>());
        Assert.Throws<ArgumentNullException>(() => factory.LoadJsonFile(() => new JsonTestPayload()));
        Assert.Throws<ArgumentNullException>(() => factory.SaveJsonFile(new JsonTestPayload()));
        Assert.Throws<ArgumentNullException>(() => factory.SaveJsonFile<JsonTestPayload>(null));
    }

    [Fact]
    public async Task AsyncFileOperations_WithNullFactory_Should_ThrowArgumentNullException()
    {
        IJsonFileSerializableFactory factory = null;
        await Assert.ThrowsAsync<ArgumentNullException>(
            () => factory.LoadJsonFileAsync<JsonTestPayload>().WaitAsync(Timeout));
        await Assert.ThrowsAsync<ArgumentNullException>(
            () => factory.LoadJsonFileAsync(() => new JsonTestPayload()).WaitAsync(Timeout));
        await Assert.ThrowsAsync<ArgumentNullException>(
            () => factory.SaveJsonFileAsync(new JsonTestPayload()).WaitAsync(Timeout));
        await Assert.ThrowsAsync<ArgumentNullException>(
            () => factory.SaveJsonFileAsync<JsonTestPayload>(null).WaitAsync(Timeout));
    }

    [Fact]
    public async Task SaveJsonFileAsync_And_LoadJsonFileAsync_Should_RoundTrip()
    {
        using var directory = new TempDirectory();
        var factory = new JsonTestFileFactory { FileName = Path.Combine(directory.Path, "payload.json") };

        await factory.SaveJsonFileAsync(new JsonTestPayload { Name = "异步", Number = 456 }).WaitAsync(Timeout);
        var loaded = await factory.LoadJsonFileAsync<JsonTestPayload>().WaitAsync(Timeout);

        Assert.Equal("异步", loaded.Name);
        Assert.Equal(456, loaded.Number);
    }

    [Fact]
    public async Task LoadJsonFileAsync_WithMissingFile_Should_ThrowFileNotFoundException()
    {
        using var directory = new TempDirectory();
        var factory = new JsonTestFileFactory { FileName = Path.Combine(directory.Path, "missing.json") };

        await Assert.ThrowsAsync<FileNotFoundException>(
            () => factory.LoadJsonFileAsync<JsonTestPayload>().WaitAsync(Timeout));
    }

    [Fact]
    public async Task LoadJsonFileAsync_WithDefaultValueAndMissingFile_Should_ReturnDefaultValue()
    {
        using var directory = new TempDirectory();
        var factory = new JsonTestFileFactory { FileName = Path.Combine(directory.Path, "missing.json") };

        var result = await factory.LoadJsonFileAsync(() => new JsonTestPayload { Name = "默认", Number = -1 })
            .WaitAsync(Timeout);

        Assert.Equal("默认", result.Name);
        Assert.Equal(-1, result.Number);
    }

    [Fact]
    public async Task LoadJsonFileAsync_WithDefaultValueAndExistingFile_Should_LoadFile()
    {
        using var directory = new TempDirectory();
        var factory = new JsonTestFileFactory { FileName = Path.Combine(directory.Path, "payload.json") };
        factory.SaveJsonFile(new JsonTestPayload { Name = "文件", Number = 1 });

        var result = await factory.LoadJsonFileAsync(() => new JsonTestPayload { Name = "默认", Number = 2 })
            .WaitAsync(Timeout);

        Assert.Equal("文件", result.Name);
        Assert.Equal(1, result.Number);
    }

    [Fact]
    public async Task SaveJsonFileAsync_WithNullObject_Should_ThrowArgumentNullException()
    {
        using var directory = new TempDirectory();
        var factory = new JsonTestFileFactory { FileName = Path.Combine(directory.Path, "payload.json") };

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => factory.SaveJsonFileAsync<JsonTestPayload>(null).WaitAsync(Timeout));
    }

    [Fact]
    public async Task LoadJsonFileAsync_WithCanceledToken_Should_ThrowOperationCanceledException()
    {
        using var directory = new TempDirectory();
        var factory = new JsonTestFileFactory { FileName = Path.Combine(directory.Path, "payload.json") };
        factory.SaveJsonFile(new JsonTestPayload { Name = "x", Number = 1 });
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => factory.LoadJsonFileAsync<JsonTestPayload>(cts.Token).WaitAsync(Timeout));
    }

    private sealed class TempDirectory : IDisposable
    {
        public TempDirectory()
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "FzLibTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path);
        }

        public string Path { get; }

        public void Dispose()
        {
            try
            {
                Directory.Delete(Path, true);
            }
            catch
            {
            }
        }
    }
}
