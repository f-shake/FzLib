using System;
using System.Reflection;
using FzLib.IO;
using Xunit;

namespace FzLib.Tests.IO;

/// <summary>
/// 通过反射覆盖 internal 的缓冲区大小选择逻辑（没有 InternalsVisibleTo）。
/// </summary>
public class FileIOHelperTests
{
    private static int InvokeGetOptimalBufferSize(long fileLength)
    {
        Type helperType = typeof(FileCopyHelper).Assembly.GetType("FzLib.IO.FileIOHelper", throwOnError: true);
        MethodInfo method = helperType.GetMethod(
            "GetOptimalBufferSize",
            BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
            ?? throw new MissingMethodException(helperType.FullName, "GetOptimalBufferSize");
        return (int)method.Invoke(null, [fileLength]);
    }

    [Theory]
    [InlineData(0L, 16 * 1024)]
    [InlineData(1023L, 16 * 1024)]
    [InlineData(1048575L, 16 * 1024)]
    [InlineData(1048576L, 1024 * 1024)]
    [InlineData(33554431L, 1024 * 1024)]
    [InlineData(33554432L, 4 * 1024 * 1024)]
    [InlineData(1099511627776L, 4 * 1024 * 1024)]
    public void GetOptimalBufferSize_ReturnsExpected(long fileLength, int expected)
    {
        Assert.Equal(expected, InvokeGetOptimalBufferSize(fileLength));
    }
}
