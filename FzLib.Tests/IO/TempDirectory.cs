using System;
using System.IO;
using System.Text;

namespace FzLib.Tests.IO;

/// <summary>
/// 在系统临时目录下创建唯一临时目录，并在 Dispose 时尽力清理。只操作该类型自己创建的临时目录。
/// </summary>
internal sealed class TempDirectory : IDisposable
{
    public TempDirectory()
    {
        Root = Path.Combine(Path.GetTempPath(), "FzLibTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Root);
    }

    public string Root { get; }

    public string CreateDir(string relativePath)
    {
        string fullPath = Path.Combine(Root, relativePath);
        Directory.CreateDirectory(fullPath);
        return fullPath;
    }

    public string WriteFile(string relativePath, byte[] content = null)
    {
        string fullPath = Path.Combine(Root, relativePath);
        string directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllBytes(fullPath, content ?? Array.Empty<byte>());
        return fullPath;
    }

    public string WriteTextFile(string relativePath, string content)
    {
        return WriteFile(relativePath, Encoding.UTF8.GetBytes(content));
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(Root))
            {
                Directory.Delete(Root, recursive: true);
            }
        }
        catch
        {
            // 清理失败不应影响测试结论，最多遗留一个临时目录。
        }
    }
}
