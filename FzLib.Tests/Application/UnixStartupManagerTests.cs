using System;
using System.IO;
using System.Reflection;
using FzLib.Application.Startup;
using Xunit;

namespace FzLib.Tests.Application
{
    [Collection(ApplicationGlobalStateCollection.Name)]
    public class UnixStartupManagerTests
    {
        [Fact]
        public void IsStartupEnabled_Should_Return_False_When_Desktop_File_Does_Not_Exist()
        {
            var manager = new UnixStartupManager();
            string appName = "FzLib.Tests.NotRegistered." + Guid.NewGuid().ToString("N");

            Assert.False(manager.IsStartupEnabled(appName));
        }

        [Fact]
        public void GetAutostartFilePath_Should_Be_Under_UserProfile_Config_Autostart_With_Desktop_Extension()
        {
            string originalXdgConfigHome = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
            try
            {
                Environment.SetEnvironmentVariable("XDG_CONFIG_HOME", null);
                var manager = new UnixStartupManager();
                string appName = "FzLib.Tests.App";
                string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                string expected = OperatingSystem.IsMacOS()
                    ? Path.Combine(userProfile, "Library", "LaunchAgents", appName + ".plist")
                    : Path.Combine(userProfile, ".config", "autostart", appName + ".desktop");

                Assert.Equal(expected, InvokeGetAutostartFilePath(manager, appName));
            }
            finally
            {
                Environment.SetEnvironmentVariable("XDG_CONFIG_HOME", originalXdgConfigHome);
            }
        }

        [Fact]
        public void GetAutostartFilePath_OnLinux_Should_Respect_XDG_CONFIG_HOME()
        {
            if (OperatingSystem.IsMacOS())
            {
                return;
            }

            string originalXdgConfigHome = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
            string tempRoot = Path.Combine(Path.GetTempPath(), "FzLibTests_" + Guid.NewGuid().ToString("N"));
            try
            {
                Environment.SetEnvironmentVariable("XDG_CONFIG_HOME", tempRoot);
                var manager = new UnixStartupManager();
                string appName = "FzLib.Tests." + Guid.NewGuid().ToString("N");

                string actual = InvokeGetAutostartFilePath(manager, appName);

                Assert.Equal(
                    Path.Combine(tempRoot, "autostart", appName + ".desktop"),
                    actual);
            }
            finally
            {
                Environment.SetEnvironmentVariable("XDG_CONFIG_HOME", originalXdgConfigHome);
                if (Directory.Exists(tempRoot))
                {
                    Directory.Delete(tempRoot, recursive: true);
                }
            }
        }

        private static string InvokeGetAutostartFilePath(UnixStartupManager manager, string appName)
        {
            MethodInfo method = typeof(UnixStartupManager).GetMethod(
                "GetAutostartFilePath",
                BindingFlags.Instance | BindingFlags.NonPublic);

            Assert.NotNull(method);
            return Assert.IsType<string>(method.Invoke(manager, new object[] { appName }));
        }
    }
}
