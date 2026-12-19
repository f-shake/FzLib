using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace FzLib.Application
{
    public static class ApplicationInfo
    {
        static ApplicationInfo()
        {
            ProgramFilePath = Process.GetCurrentProcess().MainModule.FileName;
            ProgramDirectoryPath = AppContext.BaseDirectory;
            ProgramName = NormalizeProgramName(AppDomain.CurrentDomain.FriendlyName);
        }
        public static string WorkingDirectory
        {
            get => Directory.GetCurrentDirectory();
            set => Directory.SetCurrentDirectory(value);
        }

        public static void SetWorkingDirectoryToAppPath()
        {

            WorkingDirectory = ProgramDirectoryPath;
        }

        public static string ProgramFilePath { get; }
        public static string ProgramDirectoryPath { get; }

        public static string ProgramName { get; }

        public static void Restart(Action shutdown, int delaySeconds = 1)
        {
            string[] arguments = Environment.GetCommandLineArgs().Skip(1).ToArray();
            ProcessStartInfo info = OperatingSystem.IsWindows()
                ? CreateWindowsRestartStartInfo(ProgramFilePath, arguments, delaySeconds)
                : CreateUnixRestartStartInfo(ProgramFilePath, arguments, delaySeconds);
            Process.Start(info);
            shutdown?.Invoke();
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

        private static ProcessStartInfo CreateWindowsRestartStartInfo(string executablePath,
            string[] arguments, int delaySeconds)
        {
            int delay = Math.Max(0, delaySeconds);
            string argumentList = string.Join(" ", arguments.Select(QuoteWindowsArgument));
            // 经cmd转发参数会被&、|、%等元字符重新解析；用编码后的PowerShell脚本延迟启动，
            // 再通过ProcessStartInfo按CreateProcess规则传参。
            string script = string.Join(Environment.NewLine,
                $"Start-Sleep -Seconds {delay}",
                "$startInfo = [System.Diagnostics.ProcessStartInfo]::new()",
                $"$startInfo.FileName = {QuotePowerShellLiteral(executablePath)}",
                $"$startInfo.Arguments = {QuotePowerShellLiteral(argumentList)}",
                "$startInfo.UseShellExecute = $false",
                "[System.Diagnostics.Process]::Start($startInfo) | Out-Null");
            string encodedCommand = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));

            ProcessStartInfo info = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                UseShellExecute = false,
                WindowStyle = ProcessWindowStyle.Hidden,
                CreateNoWindow = true,
            };
            info.ArgumentList.Add("-NoProfile");
            info.ArgumentList.Add("-NonInteractive");
            info.ArgumentList.Add("-EncodedCommand");
            info.ArgumentList.Add(encodedCommand);
            return info;
        }

        private static ProcessStartInfo CreateUnixRestartStartInfo(string executablePath,
            string[] arguments, int delaySeconds)
        {
            int delay = Math.Max(0, delaySeconds);
            ProcessStartInfo info = new ProcessStartInfo
            {
                FileName = "/bin/sh",
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            // 用位置参数把可执行文件和参数原样传给新进程，避免自行拼接 shell 引号。
            info.ArgumentList.Add("-c");
            info.ArgumentList.Add($"sleep {delay}; exec \"$0\" \"$@\"");
            info.ArgumentList.Add(executablePath);
            foreach (string argument in arguments)
            {
                info.ArgumentList.Add(argument);
            }
            return info;
        }

        private static string QuoteWindowsArgument(string argument)
        {
            if (string.IsNullOrEmpty(argument))
            {
                return "\"\"";
            }
            if (!argument.Any(c => char.IsWhiteSpace(c) || c == '"'))
            {
                return argument;
            }

            StringBuilder result = new StringBuilder();
            result.Append('"');
            int backslashCount = 0;
            foreach (char c in argument)
            {
                if (c == '\\')
                {
                    backslashCount++;
                    continue;
                }
                if (c == '"')
                {
                    result.Append('\\', backslashCount * 2 + 1);
                    result.Append('"');
                    backslashCount = 0;
                    continue;
                }
                if (backslashCount > 0)
                {
                    result.Append('\\', backslashCount);
                    backslashCount = 0;
                }
                result.Append(c);
            }
            if (backslashCount > 0)
            {
                result.Append('\\', backslashCount * 2);
            }
            result.Append('"');
            return result.ToString();
        }

        private static string QuotePowerShellLiteral(string value)
        {
            return "'" + value.Replace("'", "''") + "'";
        }
    }
}
