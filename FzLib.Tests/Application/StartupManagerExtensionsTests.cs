using System;
using System.Collections.Generic;
using System.Linq;
using FzLib.Application.Startup;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace FzLib.Tests.Application
{
    public class StartupManagerExtensionsTests
    {
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void IsStartupEnabled_Extension_Should_Query_Current_AppName_And_Return_Manager_Result(bool enabled)
        {
            var manager = new RecordingStartupManager { IsEnabledResult = enabled };

            bool actual = manager.IsStartupEnabled();

            Assert.Equal(enabled, actual);
            string expectedAppName = AppDomain.CurrentDomain.FriendlyName.Replace(".exe", "");
            Assert.Equal(new[] { expectedAppName }, manager.QueriedAppNames);
        }

        [Fact]
        public void AddStartupManager_Should_Register_Platform_Manager_As_Singleton()
        {
            var services = new ServiceCollection();

            IServiceCollection returned = services.AddStartupManager();

            Assert.Same(services, returned);
            ServiceDescriptor descriptor = Assert.Single(
                services,
                d => d.ServiceType == typeof(IStartupManager));
            Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime);

            if (OperatingSystem.IsWindows())
            {
                Assert.Equal(typeof(WindowsStartupManager), descriptor.ImplementationType);
            }
            else if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
            {
                Assert.Equal(typeof(UnixStartupManager), descriptor.ImplementationType);
            }
            else
            {
                Assert.Fail("不支持的平台不应注册启动管理器。");
            }
        }

        [Fact]
        public void TryAddStartupManager_Should_Register_Manager_On_Supported_Platform()
        {
            var services = new ServiceCollection();

            IServiceCollection returned = services.TryAddStartupManager();

            Assert.Same(services, returned);
            ServiceDescriptor descriptor = Assert.Single(
                services,
                d => d.ServiceType == typeof(IStartupManager));
            Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime);
        }

        [Fact]
        public void TryAddStartupManager_Should_Not_Add_Duplicate_Or_Override_Existing_Registration()
        {
            var services = new ServiceCollection();
            var existing = new RecordingStartupManager();
            services.AddSingleton<IStartupManager>(existing);

            services.TryAddStartupManager();
            services.TryAddStartupManager();

            ServiceDescriptor descriptor = Assert.Single(
                services,
                d => d.ServiceType == typeof(IStartupManager));
            Assert.Same(existing, descriptor.ImplementationInstance);
        }

        [Fact]
        public void TryAddStartupManager_CalledTwice_Should_Only_Add_One_Descriptor()
        {
            var services = new ServiceCollection();

            services.TryAddStartupManager();
            services.TryAddStartupManager();

            Assert.Single(services, d => d.ServiceType == typeof(IStartupManager));
        }

        /// <summary>
        /// 只记录查询调用的伪造管理器。本测试类绝不调用 EnableStartup/DisableStartup，
        /// 避免触碰真实注册表或启动文件夹。
        /// </summary>
        private sealed class RecordingStartupManager : IStartupManager
        {
            public bool IsEnabledResult { get; set; }

            public List<string> QueriedAppNames { get; } = new();

            public void EnableStartup(string appName, string executablePath, string arguments = "")
                => throw new NotSupportedException("测试中不允许调用会写入启动项的 EnableStartup。");

            public void DisableStartup(string appName)
                => throw new NotSupportedException("测试中不允许调用会删除启动项的 DisableStartup。");

            public bool IsStartupEnabled(string appName)
            {
                QueriedAppNames.Add(appName);
                return IsEnabledResult;
            }
        }
    }
}
