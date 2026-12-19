using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Xunit;

namespace FzLib.Avalonia.Tests;

public class ScaffoldSmokeTests
{
    [AvaloniaFact]
    public void Headless_Application_Should_Be_Initialized()
    {
        Assert.NotNull(global::Avalonia.Application.Current);
        Assert.IsType<TestApp>(global::Avalonia.Application.Current);
        Assert.True(Dispatcher.UIThread.CheckAccess());
    }
}
