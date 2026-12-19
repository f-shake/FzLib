using System;
using System.IO;
using System.Security;

namespace FzLib.Application.Startup
{
    public class UnixStartupManager : IStartupManager
    {
        private string GetAutostartFilePath(string appName)
        {
            if (OperatingSystem.IsMacOS())
            {
                string launchAgents = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    "Library", "LaunchAgents");
                return Path.Combine(launchAgents, $"{appName}.plist");
            }

            string configHome = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
            if (string.IsNullOrWhiteSpace(configHome) || !Path.IsPathRooted(configHome))
            {
                configHome = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    ".config");
            }
            return Path.Combine(Path.Combine(configHome, "autostart"), $"{appName}.desktop");
        }

        public void EnableStartup(string appName, string executablePath, string arguments = "")
        {
            string startupFilePath = GetAutostartFilePath(appName);
            if (OperatingSystem.IsMacOS())
            {
                string command = QuotePosixArgument(executablePath) +
                                 (string.IsNullOrWhiteSpace(arguments) ? "" : " " + arguments);
                string plist = $"""
                    <?xml version="1.0" encoding="UTF-8"?>
                    <!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
                    <plist version="1.0">
                    <dict>
                        <key>Label</key>
                        <string>{SecurityElement.Escape(appName)}</string>
                        <key>ProgramArguments</key>
                        <array>
                            <string>/bin/sh</string>
                            <string>-c</string>
                            <string>{SecurityElement.Escape("exec " + command)}</string>
                        </array>
                        <key>RunAtLoad</key>
                        <true/>
                    </dict>
                    </plist>
                    """;
                Directory.CreateDirectory(Path.GetDirectoryName(startupFilePath));
                File.WriteAllText(startupFilePath, plist);
                return;
            }

            string desktopFileContent = $"[Desktop Entry]\n" +
                                        "Type=Application\n" +
                                        $"Name={appName}\n" +
                                        $"Exec=\"{executablePath}\" {arguments}\n" +
                                        "X-GNOME-Autostart-enabled=true\n";

            Directory.CreateDirectory(Path.GetDirectoryName(startupFilePath));
            File.WriteAllText(startupFilePath, desktopFileContent);
        }

        public void DisableStartup(string appName)
        {
            string desktopFilePath = GetAutostartFilePath(appName);
            if (File.Exists(desktopFilePath))
            {
                File.Delete(desktopFilePath);
            }
        }

        public bool IsStartupEnabled(string appName)
        {
            string desktopFilePath = GetAutostartFilePath(appName);
            return File.Exists(desktopFilePath);
        }

        private static string QuotePosixArgument(string argument)
        {
            return "'" + argument.Replace("'", "'\\''") + "'";
        }
    }
}
