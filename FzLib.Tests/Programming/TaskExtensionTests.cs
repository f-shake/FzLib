using FzLib.Programming;
using Xunit;

namespace FzLib.Tests.Programming;

public class TaskExtensionTests
{
    private static readonly TimeSpan LongTimeout = TimeSpan.FromSeconds(5);

    private static Task CreateNeverCompletingTask()
        => new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously).Task;

    private static Task<int> CreateNeverCompletingTaskOfInt()
        => new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously).Task;

    [Fact]
    public async Task TimeoutAfter_NullTask_ThrowsArgumentNullException()
    {
        Task task = null;

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => task.TimeoutAfter(LongTimeout).WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task TimeoutAfter_CompletedTask_CompletesEvenWithZeroTimeout()
    {
        await Task.CompletedTask.TimeoutAfter(TimeSpan.Zero).WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task TimeoutAfter_AlreadyFaultedTask_PropagatesOriginalException()
    {
        Task task = Task.FromException(new InvalidOperationException("fault"));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => task.TimeoutAfter(LongTimeout).WaitAsync(TimeSpan.FromSeconds(5)));

        Assert.Equal("fault", exception.Message);
    }

    [Fact]
    public async Task TimeoutAfter_AlreadyCanceledTask_PropagatesCancellation()
    {
        Task task = Task.FromCanceled(new CancellationToken(canceled: true));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => task.TimeoutAfter(LongTimeout).WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task TimeoutAfter_TaskCompletesBeforeTimeout_Completes()
    {
        var source = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task waitTask = source.Task.TimeoutAfter(LongTimeout);

        source.TrySetResult();

        await waitTask.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task TimeoutAfter_TaskThrowsBeforeTimeout_PropagatesException()
    {
        var source = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task waitTask = source.Task.TimeoutAfter(LongTimeout);

        source.TrySetException(new InvalidOperationException("late fault"));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => waitTask.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal("late fault", exception.Message);
    }

    [Fact]
    public async Task TimeoutAfter_TaskIsCanceledBeforeTimeout_PropagatesCancellation()
    {
        using var cts = new CancellationTokenSource();
        var source = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task waitTask = source.Task.TimeoutAfter(LongTimeout);

        source.TrySetCanceled(cts.Token);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => waitTask.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task TimeoutAfter_TaskDoesNotComplete_ThrowsTimeoutException()
    {
        var exception = await Assert.ThrowsAsync<TimeoutException>(
            () => CreateNeverCompletingTask().TimeoutAfter(TimeSpan.FromMilliseconds(100))
                .WaitAsync(TimeSpan.FromSeconds(5)));

        Assert.Contains("任务未在", exception.Message);
        Assert.Contains("秒内完成", exception.Message);
    }

    [Fact]
    public async Task TimeoutAfter_ZeroTimeout_ThrowsTimeoutExceptionForIncompleteTask()
    {
        await Assert.ThrowsAsync<TimeoutException>(
            () => CreateNeverCompletingTask().TimeoutAfter(TimeSpan.Zero)
                .WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task TimeoutAfterGeneric_NullTask_ThrowsArgumentNullException()
    {
        Task<int> task = null;

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => task.TimeoutAfter(LongTimeout).WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task TimeoutAfterGeneric_CompletedTask_ReturnsResult()
    {
        Task<int> task = Task.FromResult(42);

        int result = await task.TimeoutAfter(TimeSpan.Zero).WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(42, result);
    }

    [Fact]
    public async Task TimeoutAfterGeneric_AlreadyFaultedTask_PropagatesOriginalException()
    {
        Task<int> task = Task.FromException<int>(new InvalidOperationException("fault"));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => task.TimeoutAfter(LongTimeout).WaitAsync(TimeSpan.FromSeconds(5)));

        Assert.Equal("fault", exception.Message);
    }

    [Fact]
    public async Task TimeoutAfterGeneric_AlreadyCanceledTask_PropagatesCancellation()
    {
        Task<int> task = Task.FromCanceled<int>(new CancellationToken(canceled: true));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => task.TimeoutAfter(LongTimeout).WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task TimeoutAfterGeneric_TaskCompletesBeforeTimeout_ReturnsResult()
    {
        var source = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<int> waitTask = source.Task.TimeoutAfter(LongTimeout);

        source.TrySetResult(7);

        Assert.Equal(7, await waitTask.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task TimeoutAfterGeneric_TaskDoesNotComplete_ThrowsTimeoutException()
    {
        var exception = await Assert.ThrowsAsync<TimeoutException>(
            () => CreateNeverCompletingTaskOfInt().TimeoutAfter(TimeSpan.FromMilliseconds(100))
                .WaitAsync(TimeSpan.FromSeconds(5)));

        Assert.Contains("任务未在", exception.Message);
    }

    [Fact]
    public async Task TimeoutAfter_MultipleTasksWithLongTimeout_EachCompletesIndependently()
    {
        var sources = Enumerable.Range(0, 8)
            .Select(_ => new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously))
            .ToArray();
        Task<int>[] tasks = sources.Select(source => source.Task.TimeoutAfter(LongTimeout)).ToArray();

        for (int i = 0; i < sources.Length; i++)
        {
            sources[i].TrySetResult(i);
        }

        int[] results = await Task.WhenAll(tasks).WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(Enumerable.Range(0, 8), results);
    }
}
