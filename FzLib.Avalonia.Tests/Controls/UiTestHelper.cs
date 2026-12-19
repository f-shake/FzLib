using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace FzLib.Avalonia.Tests.Controls;

/// <summary>
/// 无头测试中用于把控件放进 Window、触发模板应用与布局的小型辅助。
/// </summary>
internal static class UiTestHelper
{
    public static Window Show(Control content, double width = 400, double height = 400)
    {
        Window window = new Window
        {
            Width = width,
            Height = height,
            Content = content
        };
        window.Show();
        Pump();
        return window;
    }

    public static void Pump()
    {
        // 模板应用、布局与绑定可能分别排队在不同优先级，多跑几轮以稳定下来。
        for (int i = 0; i < 3; i++)
        {
            Dispatcher.UIThread.RunJobs();
        }
    }

    public static void Click(Button button)
    {
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, button));
    }
}
