using Avalonia;
using Avalonia.Headless;
using Avalonia.Themes.Fluent;
using FzLib.Avalonia.Styles;
using Xunit;

[assembly: AvaloniaTestApplication(typeof(FzLib.Avalonia.Tests.TestAppBuilder))]
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace FzLib.Avalonia.Tests;

public class TestApp : global::Avalonia.Application
{
    public override void Initialize()
    {
        // 让需要模板/控件主题的 Avalonia 测试可以应用真实的 Fluent + FzLib 样式。
        Styles.Add(new FluentTheme());
        Styles.Add(new FzLibAvaloniaStyles());
    }
}

public static class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<TestApp>()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions());
    }
}
