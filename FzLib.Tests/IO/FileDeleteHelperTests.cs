using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using FzLib.IO;
using Xunit;

namespace FzLib.Tests.IO;

public class FileDeleteHelperTests
{
    [Fact]
    public void ClearCache_IsSafeToCallRepeatedly()
    {
        FileDeleteHelper.ClearCache();
        FileDeleteHelper.ClearCache();
    }

    [Fact]
    public void DirectlyDelete_MissingPath_ThrowsFileNotFoundException()
    {
        using var temp = new TempDirectory();
        string missing = Path.Combine(temp.Root, "missing");

        Assert.Throws<FileNotFoundException>(() => FileDeleteHelper.DirectlyDelete(missing));
    }

    [Fact]
    public void DeleteToRecycleBin_MissingPath_ThrowsFileNotFoundException()
    {
        using var temp = new TempDirectory();
        string missing = Path.Combine(temp.Root, "missing");

        Assert.Throws<FileNotFoundException>(() => FileDeleteHelper.DeleteToRecycleBin(missing));
    }

    [Fact]
    public void LinuxTrashCommand_UsesExpectedArguments()
    {
        MethodInfo method = typeof(FileDeleteHelper).GetMethod(
            "CreateLinuxTrashStartInfo", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(method);

        var trashPut = (ProcessStartInfo)method.Invoke(null, new object[] { "trash-put", "/tmp/a b" });
        Assert.Equal("trash-put", trashPut.FileName);
        Assert.Equal(new[] { "/tmp/a b" }, trashPut.ArgumentList.ToArray());

        var gio = (ProcessStartInfo)method.Invoke(null, new object[] { "gio", "/tmp/a b" });
        Assert.Equal("gio", gio.FileName);
        Assert.Equal(new[] { "trash", "/tmp/a b" }, gio.ArgumentList.ToArray());
    }

    [Fact]
    public void MacOSTrashCommand_QuotesPathForAppleScript()
    {
        MethodInfo method = typeof(FileDeleteHelper).GetMethod(
            "CreateMacOSTrashStartInfo", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(method);
        string path = "/tmp/a\"b\\c";

        var startInfo = (ProcessStartInfo)method.Invoke(null, new object[] { path });

        Assert.Equal("/usr/bin/osascript", startInfo.FileName);
        string[] arguments = startInfo.ArgumentList.ToArray();
        Assert.Equal("-e", arguments[0]);
        Assert.Equal(
            "tell application \"Finder\" to delete POSIX file \"/tmp/a\\\"b\\\\c\"",
            arguments[1]);
    }

    [Fact(Skip = "安全限制：按任务要求不调用会真正删除真实文件的公开方法，仅测试了不存在路径的分支")]
    public void DirectlyDelete_ExistingTempFile_DeletesFile()
    {
        using var temp = new TempDirectory();
        string path = temp.WriteTextFile("a.txt", "a");

        FileDeleteHelper.DirectlyDelete(path);

        Assert.False(File.Exists(path));
    }

    [Fact(Skip = "安全限制：按任务要求不把真实文件移入系统回收站；Linux/macOS 回收站命令参数错误为已知缺陷（FileDeleteHelper.cs:177、253），未在 Windows 上验证")]
    public void DeleteToRecycleBin_ExistingTempFile_RemovesOriginalPath()
    {
        using var temp = new TempDirectory();
        string path = temp.WriteTextFile("a.txt", "a");

        FileDeleteHelper.DeleteToRecycleBin(path);

        Assert.False(File.Exists(path));
    }
}
