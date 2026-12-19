using System.Threading.Tasks;
using Avalonia.Headless.XUnit;
using CommunityToolkit.Mvvm.Input;
using FzLib.Avalonia.Controls;
using Xunit;

namespace FzLib.Avalonia.Tests.Controls;

public class CancelableTaskButtonTests
{
    [AvaloniaFact]
    public void Constructor_ShouldUseDefaultContentsAndNoCommands()
    {
        CancelableTaskButton button = new CancelableTaskButton();

        Assert.Null(button.TaskCommand);
        Assert.Null(button.CancelCommand);
        Assert.Null(button.Command);
        Assert.Equal("执行", button.ExecuteContent);
        Assert.Equal("取消", button.CancelContent);
        Assert.Equal("执行", button.Content);
    }

    [AvaloniaFact]
    public void TaskCommand_ShouldBecomeTheButtonCommand()
    {
        CancelableTaskButton button = new CancelableTaskButton();
        AsyncRelayCommand command = new AsyncRelayCommand(() => Task.CompletedTask);

        button.TaskCommand = command;

        Assert.Same(command, button.TaskCommand);
        Assert.Same(command, button.Command);
    }

    [AvaloniaFact]
    public async Task RunningTaskCommand_ShouldSwitchToCancelCommandAndCancelContent()
    {
        TaskCompletionSource gate = new TaskCompletionSource();
        AsyncRelayCommand command = new AsyncRelayCommand(() => gate.Task);
        RelayCommand cancelCommand = new RelayCommand(() => { });
        CancelableTaskButton button = new CancelableTaskButton
        {
            TaskCommand = command,
            CancelCommand = cancelCommand
        };

        Task execution = command.ExecuteAsync(null);
        try
        {
            Assert.True(command.IsRunning);
            Assert.Same(cancelCommand, button.Command);
            Assert.Equal("取消", button.Content);
        }
        finally
        {
            gate.SetResult();
        }

        await execution.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.False(command.IsRunning);
        Assert.Same(command, button.Command);
        Assert.Equal("执行", button.Content);
    }

    [AvaloniaFact]
    public async Task ReplacingTaskCommand_ShouldUnsubscribeFromTheOldCommand()
    {
        TaskCompletionSource gate = new TaskCompletionSource();
        AsyncRelayCommand oldCommand = new AsyncRelayCommand(() => gate.Task);
        AsyncRelayCommand newCommand = new AsyncRelayCommand(() => Task.CompletedTask);
        CancelableTaskButton button = new CancelableTaskButton
        {
            TaskCommand = oldCommand
        };

        button.TaskCommand = newCommand;
        Assert.Same(newCommand, button.Command);

        Task execution = oldCommand.ExecuteAsync(null);
        try
        {
            Assert.True(oldCommand.IsRunning);
            Assert.Same(newCommand, button.Command);
            Assert.Equal("执行", button.Content);
        }
        finally
        {
            gate.SetResult();
        }

        await execution.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Same(newCommand, button.Command);
        Assert.Equal("执行", button.Content);
    }

    [AvaloniaFact]
    public async Task CommandThatFails_ShouldStillRestoreExecuteState()
    {
        AsyncRelayCommand command = new AsyncRelayCommand(() => Task.FromException(new InvalidOperationException("失败")));
        CancelableTaskButton button = new CancelableTaskButton
        {
            TaskCommand = command
        };

        await Assert.ThrowsAsync<InvalidOperationException>(() => command.ExecuteAsync(null));

        Assert.False(command.IsRunning);
        Assert.Same(command, button.Command);
        Assert.Equal("执行", button.Content);
    }

    [AvaloniaFact]
    public void CancelCommand_ShouldBeSettableIndependently()
    {
        RelayCommand cancelCommand = new RelayCommand(() => { });
        CancelableTaskButton button = new CancelableTaskButton();

        button.CancelCommand = cancelCommand;
        button.CancelContent = "停止";

        Assert.Same(cancelCommand, button.CancelCommand);
        Assert.Equal("停止", button.CancelContent);
    }

    [AvaloniaFact]
    public void ExecuteContent_ShouldBeSettable()
    {
        CancelableTaskButton button = new CancelableTaskButton();

        button.ExecuteContent = "开始";

        Assert.Equal("开始", button.ExecuteContent);
    }

    [AvaloniaFact]
    public void SettingExecuteContent_ShouldUpdateContentWhileIdle()
    {
        CancelableTaskButton button = new CancelableTaskButton();

        button.ExecuteContent = "开始";

        Assert.Equal("开始", button.Content);
    }

    [AvaloniaFact]
    public void ClearingTaskCommand_ShouldClearCommand()
    {
        AsyncRelayCommand command = new AsyncRelayCommand(() => Task.CompletedTask);
        CancelableTaskButton button = new CancelableTaskButton
        {
            TaskCommand = command
        };

        button.TaskCommand = null;

        Assert.Null(button.Command);
    }
}
