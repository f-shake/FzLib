using System;
using FzLib.Application.Startup;
using Xunit;

namespace FzLib.Tests.Application
{
    public class WindowsStartupManagerTests
    {
        [Fact]
        public void IsStartupEnabled_Should_Return_False_For_Unregistered_Application()
        {
            if (!OperatingSystem.IsWindows())
            {
                return;
            }

            var manager = new WindowsStartupManager();
            string appName = "FzLib.Tests.Unregistered." + Guid.NewGuid().ToString("N");

            Assert.False(manager.IsStartupEnabled(appName));
            Assert.False(manager.IsStartupEnabled(appName));
        }

    }
}
