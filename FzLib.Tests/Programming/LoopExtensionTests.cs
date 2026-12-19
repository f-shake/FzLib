using System.Collections;
using FzLib.Programming;
using Xunit;

namespace FzLib.Tests.Programming;

public class LoopExtensionTests
{
    [Fact]
    public void ForEach_Generic_VisitsElementsInOrder()
    {
        int[] source = [3, 1, 2];
        var visited = new List<int>();

        source.ForEach(visited.Add);

        Assert.Equal(new[] { 3, 1, 2 }, visited);
    }

    [Fact]
    public void ForEach_Generic_EmptySource_DoesNotInvokeAction()
    {
        int calls = 0;

        Array.Empty<int>().ForEach(_ => calls++);

        Assert.Equal(0, calls);
    }

    [Fact]
    public void ForEach_Generic_ActionThrows_StopsIterationAndPropagates()
    {
        int[] source = [1, 2, 3];
        var visited = new List<int>();

        var exception = Assert.Throws<InvalidOperationException>(() =>
            source.ForEach(item =>
            {
                visited.Add(item);
                if (item == 2)
                {
                    throw new InvalidOperationException("stop");
                }
            }));

        Assert.Equal("stop", exception.Message);
        Assert.Equal(new[] { 1, 2 }, visited);
    }

    [Fact]
    public void ForEach_Generic_NullSource_Throws()
    {
        IEnumerable<int> source = null;

        Assert.ThrowsAny<Exception>(() => source.ForEach(_ => { }));
    }

    [Fact]
    public void ForEach_NonGeneric_VisitsElementsInOrder()
    {
        IEnumerable source = new ArrayList { 1, "two", null };
        var visited = new List<object>();

        source.ForEach(item => visited.Add(item));

        Assert.Equal(new object[] { 1, "two", null }, visited);
    }

    [Fact]
    public void ForEach_NonGeneric_EmptySource_DoesNotInvokeAction()
    {
        IEnumerable source = Array.Empty<int>();
        int calls = 0;

        source.ForEach(_ => calls++);

        Assert.Equal(0, calls);
    }

    [Fact]
    public void ForEach_NonGeneric_ActionThrows_StopsIterationAndPropagates()
    {
        IEnumerable source = new object[] { 1, 2, 3 };
        var visited = new List<object>();

        Assert.Throws<InvalidOperationException>(() =>
            source.ForEach(item =>
            {
                visited.Add(item);
                if ((int)item == 2)
                {
                    throw new InvalidOperationException();
                }
            }));

        Assert.Equal(new object[] { 1, 2 }, visited);
    }

    [Fact]
    public async Task ForEachAsync_ExecutesActionsSequentially()
    {
        int[] source = [1, 2, 3];
        var enteredFirst = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = new List<int>();
        var finished = new List<int>();

        Task task = source.ForEachAsync(async item =>
        {
            started.Add(item);
            if (item == 1)
            {
                enteredFirst.TrySetResult(true);
                await gate.Task;
            }

            await Task.Yield();
            finished.Add(item);
        });

        await enteredFirst.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(new[] { 1 }, started);
        Assert.Empty(finished);

        gate.TrySetResult(true);
        await task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(new[] { 1, 2, 3 }, started);
        Assert.Equal(new[] { 1, 2, 3 }, finished);
    }

    [Fact]
    public async Task ForEachAsync_EmptySource_CompletesWithoutInvokingAction()
    {
        int calls = 0;

        await Array.Empty<int>()
            .ForEachAsync(_ =>
            {
                calls++;
                return Task.CompletedTask;
            })
            .WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(0, calls);
    }

    [Fact]
    public async Task ForEachAsync_ActionThrows_StopsAndFaultsReturnedTask()
    {
        int[] source = [1, 2, 3];
        var visited = new List<int>();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            source.ForEachAsync(item =>
            {
                visited.Add(item);
                if (item == 2)
                {
                    throw new InvalidOperationException("stop");
                }

                return Task.CompletedTask;
            }).WaitAsync(TimeSpan.FromSeconds(5)));

        Assert.Equal("stop", exception.Message);
        Assert.Equal(new[] { 1, 2 }, visited);
    }

    [Fact]
    public async Task ForEachAsync_ActionReturnsFaultedTask_PropagatesException()
    {
        int[] source = [1, 2];
        var visited = new List<int>();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            source.ForEachAsync(item =>
            {
                visited.Add(item);
                return Task.FromException(new InvalidOperationException("fault"));
            }).WaitAsync(TimeSpan.FromSeconds(5)));

        Assert.Equal("fault", exception.Message);
        Assert.Equal(new[] { 1 }, visited);
    }

    [Fact]
    public async Task ForEachAsync_NullSource_Throws()
    {
        IEnumerable<int> source = null;

        await Assert.ThrowsAnyAsync<Exception>(() =>
            source.ForEachAsync(_ => Task.CompletedTask).WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public void ForRange_StartAndExclusiveEnd_VisitsExpectedSequence()
    {
        var values = new List<int>();

        LoopExtension.ForRange(2, 5, values.Add);

        Assert.Equal(new[] { 2, 3, 4 }, values);
    }

    [Fact]
    public void ForRange_StartEqualsEnd_DoesNotInvokeAction()
    {
        int calls = 0;

        LoopExtension.ForRange(5, 5, _ => calls++);

        Assert.Equal(0, calls);
    }

    [Fact]
    public void ForRange_StartGreaterThanEnd_DoesNotInvokeAction()
    {
        int calls = 0;

        LoopExtension.ForRange(5, 2, _ => calls++);

        Assert.Equal(0, calls);
    }

    [Fact]
    public void ForRange_NegativeValues_VisitsExpectedSequence()
    {
        var values = new List<int>();

        LoopExtension.ForRange(-2, 2, values.Add);

        Assert.Equal(new[] { -2, -1, 0, 1 }, values);
    }

    [Fact]
    public void ForRange_WithOnlyEnd_StartsFromZero()
    {
        var values = new List<int>();

        LoopExtension.ForRange(4, values.Add);

        Assert.Equal(new[] { 0, 1, 2, 3 }, values);
    }

    [Fact]
    public void ForRange_WithOnlyEnd_Zero_DoesNotInvokeAction()
    {
        int calls = 0;

        LoopExtension.ForRange(0, _ => calls++);

        Assert.Equal(0, calls);
    }

    [Fact]
    public void ForRange_ActionThrows_StopsIterationAndPropagates()
    {
        var values = new List<int>();

        Assert.Throws<InvalidOperationException>(() =>
            LoopExtension.ForRange(0, 5, item =>
            {
                values.Add(item);
                if (item == 2)
                {
                    throw new InvalidOperationException();
                }
            }));

        Assert.Equal(new[] { 0, 1, 2 }, values);
    }

    [Fact]
    public void ForRange_NullAction_Throws()
    {
        Assert.ThrowsAny<Exception>(() => LoopExtension.ForRange(0, 1, null));
    }
}
