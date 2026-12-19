using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using FzLib.Application;
using Xunit;

namespace FzLib.Tests.Application
{
    /// <summary>
    /// 修改当前工作目录、挂接全局异常事件等测试会改变进程级状态，
    /// 通过禁用并行化的集合避免与其它测试相互干扰。
    /// </summary>
    [CollectionDefinition("FzLib.Tests.Application.GlobalState", DisableParallelization = true)]
    public sealed class ApplicationGlobalStateCollection
    {
        public const string Name = "FzLib.Tests.Application.GlobalState";
    }

    [Collection(ApplicationGlobalStateCollection.Name)]
    public class ApplicationInfoTests
    {
        [Fact]
        public void ProgramFilePath_Should_Be_NonEmpty_Rooted_And_Exist()
        {
            Assert.False(string.IsNullOrWhiteSpace(ApplicationInfo.ProgramFilePath));
            Assert.True(Path.IsPathRooted(ApplicationInfo.ProgramFilePath));
            Assert.True(
                File.Exists(ApplicationInfo.ProgramFilePath),
                $"程序文件路径不存在：{ApplicationInfo.ProgramFilePath}");
        }

        [Fact]
        public void ProgramDirectoryPath_Should_Equal_AppContext_BaseDirectory_And_Exist()
        {
            Assert.Equal(AppContext.BaseDirectory, ApplicationInfo.ProgramDirectoryPath);
            Assert.True(Directory.Exists(ApplicationInfo.ProgramDirectoryPath));
        }

        [Fact]
        public void ProgramName_Should_Be_NonEmpty_And_Derived_From_Current_Domain_FriendlyName()
        {
            string friendlyName = AppDomain.CurrentDomain.FriendlyName;

            Assert.False(string.IsNullOrWhiteSpace(ApplicationInfo.ProgramName));
            Assert.True(
                friendlyName == ApplicationInfo.ProgramName ||
                friendlyName.StartsWith(ApplicationInfo.ProgramName + ".", StringComparison.Ordinal),
                $"ProgramName（{ApplicationInfo.ProgramName}）应来自当前域名称（{friendlyName}）。");
        }

        [Fact]
        public void WorkingDirectory_Should_RoundTrip_And_Restore_Original_Directory()
        {
            string original = ApplicationInfo.WorkingDirectory;
            string target = Path.GetTempPath();
            try
            {
                ApplicationInfo.WorkingDirectory = target;

                Assert.Equal(
                    NormalizeDirectory(target),
                    NormalizeDirectory(ApplicationInfo.WorkingDirectory),
                    ignoreCase: OperatingSystem.IsWindows());
            }
            finally
            {
                ApplicationInfo.WorkingDirectory = original;
            }

            Assert.Equal(original, ApplicationInfo.WorkingDirectory);
        }

        [Fact]
        public void SetWorkingDirectoryToAppPath_Should_Set_WorkingDirectory_To_ProgramDirectoryPath()
        {
            string original = ApplicationInfo.WorkingDirectory;
            try
            {
                ApplicationInfo.SetWorkingDirectoryToAppPath();

                Assert.Equal(
                    NormalizeDirectory(ApplicationInfo.ProgramDirectoryPath),
                    NormalizeDirectory(ApplicationInfo.WorkingDirectory),
                    ignoreCase: OperatingSystem.IsWindows());
            }
            finally
            {
                ApplicationInfo.WorkingDirectory = original;
            }

            Assert.Equal(original, ApplicationInfo.WorkingDirectory);
        }

        [Fact]
        public void Restart_Should_Support_NonWindows_And_Preserve_Arguments()
        {
            string[] arguments = { "--foo", "a b", "x'y", "a&b" };
            MethodInfo unixMethod = typeof(ApplicationInfo).GetMethod(
                "CreateUnixRestartStartInfo",
                BindingFlags.NonPublic | BindingFlags.Static);
            Assert.NotNull(unixMethod);
            ProcessStartInfo unixInfo = Assert.IsType<ProcessStartInfo>(
                unixMethod.Invoke(null, new object[] { "/tmp/app", arguments, 2 }));

            Assert.Equal("/bin/sh", unixInfo.FileName);
            Assert.False(unixInfo.UseShellExecute);
            string[] unixArguments = unixInfo.ArgumentList.ToArray();
            Assert.Equal("-c", unixArguments[0]);
            Assert.Equal("sleep 2; exec \"$0\" \"$@\"", unixArguments[1]);
            Assert.Equal("/tmp/app", unixArguments[2]);
            Assert.Equal(arguments, unixArguments.Skip(3).ToArray());

            MethodInfo windowsMethod = typeof(ApplicationInfo).GetMethod(
                "CreateWindowsRestartStartInfo",
                BindingFlags.NonPublic | BindingFlags.Static);
            Assert.NotNull(windowsMethod);
            ProcessStartInfo windowsInfo = Assert.IsType<ProcessStartInfo>(
                windowsMethod.Invoke(null, new object[] { @"C:\Program Files\App\App.exe", arguments, 3 }));

            Assert.Equal("powershell.exe", windowsInfo.FileName);
            Assert.False(windowsInfo.UseShellExecute);
            Assert.Contains("-EncodedCommand", windowsInfo.ArgumentList);
            string encodedCommand = windowsInfo.ArgumentList[^1];
            string script = Encoding.Unicode.GetString(Convert.FromBase64String(encodedCommand));
            Assert.Contains("Start-Sleep -Seconds 3", script);
            Assert.Contains(@"'C:\Program Files\App\App.exe'", script);
            Assert.Contains(@"'--foo ""a b"" x''y a&b'", script);
        }

        [Fact]
        public void ProgramName_Should_Preserve_Dots_In_Application_Name()
        {
            MethodInfo normalizeMethod = typeof(ApplicationInfo).GetMethod(
                "NormalizeProgramName",
                BindingFlags.NonPublic | BindingFlags.Static);
            Assert.NotNull(normalizeMethod);

            Assert.Equal("FzLib.Samples", normalizeMethod.Invoke(null, new object[] { "FzLib.Samples" }));
            Assert.Equal("FzLib.Samples", normalizeMethod.Invoke(null, new object[] { "FzLib.Samples.dll" }));
            Assert.Equal("FzLib.Samples", normalizeMethod.Invoke(null, new object[] { "FzLib.Samples.exe" }));
            Assert.Equal(
                NormalizeProgramName(AppDomain.CurrentDomain.FriendlyName),
                ApplicationInfo.ProgramName);
        }

        private static string NormalizeProgramName(string friendlyName)
        {
            if (friendlyName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ||
                friendlyName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            {
                return friendlyName[..^4];
            }
            return friendlyName;
        }

        private static string NormalizeDirectory(string path)
            => Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
    }
}
