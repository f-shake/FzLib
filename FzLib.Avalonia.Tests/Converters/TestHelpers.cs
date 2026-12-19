using System.Globalization;

namespace FzLib.Avalonia.Tests.Converters;

/// <summary>
/// 在测试期间切换当前线程的区域性，结束后恢复，避免影响其它测试。
/// </summary>
internal sealed class CultureScope : IDisposable
{
    private readonly CultureInfo originalCulture;
    private readonly CultureInfo originalUiCulture;

    public CultureScope(string cultureName)
    {
        originalCulture = CultureInfo.CurrentCulture;
        originalUiCulture = CultureInfo.CurrentUICulture;
        var culture = CultureInfo.GetCultureInfo(cultureName);
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
    }

    public void Dispose()
    {
        CultureInfo.CurrentCulture = originalCulture;
        CultureInfo.CurrentUICulture = originalUiCulture;
    }
}

/// <summary>
/// 在临时目录中创建测试文件，释放时删除。
/// </summary>
internal sealed class TempFile : IDisposable
{
    private readonly string directory;

    public TempFile(string extension, byte[] content = null)
    {
        directory = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(),
            "FzLib.Avalonia.Tests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        Path = System.IO.Path.Combine(directory, "test" + extension);
        File.WriteAllBytes(Path, content ?? Array.Empty<byte>());
    }

    public string Path { get; }

    public void Dispose()
    {
        try
        {
            Directory.Delete(directory, true);
        }
        catch
        {
            // 清理失败不影响测试结果。
        }
    }
}
