using System;
using System.Threading.Tasks;
using FzLib.Avalonia.Controls;
using Xunit;

namespace FzLib.Avalonia.Tests.Controls;

public class ProgressOverlayServiceTests
{
    [Fact]
    public async Task Unregister_DuringRunningTask_ShouldNotThrowOnFinally()
    {
        var service = new ProgressOverlayService();
        var started = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        bool? visible = null;
        service.Register(value => visible = value, _ => { }, null, null, null, null);

        Task run = service.WithOverlayAsync(async () =>
        {
            started.SetResult(true);
            await release.Task;
        });
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.True(visible);

        service.Unregister();
        release.SetResult(true);

        Exception exception = await Record.ExceptionAsync(() => run.WaitAsync(TimeSpan.FromSeconds(5)));

        Assert.Null(exception);
    }
}
