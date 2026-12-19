using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using FzLib.Avalonia.Dialogs;

namespace FzLib.Avalonia.Tests.Dialogs;

/// <summary>
/// 记录 DialogHost.Close/Close(result) 的实现，避免测试去创建真实的窗口/弹窗容器。
/// </summary>
internal sealed class RecordingDialogContainer : IDialogHostContainer
{
    public List<object> Results { get; } = new List<object>();

    public void Close()
    {
        Results.Add(null);
    }

    public void Close(object result)
    {
        Results.Add(result);
    }
}

internal static class DialogTestHelper
{
    public static RecordingDialogContainer AttachContainer(DialogHost dialog)
    {
        RecordingDialogContainer container = new RecordingDialogContainer();
        FieldInfo field = typeof(DialogHost).GetField("dialogContainer",
            BindingFlags.Instance | BindingFlags.NonPublic);
        if (field == null)
        {
            throw new InvalidOperationException("找不到 DialogHost.dialogContainer 字段");
        }

        field.SetValue(dialog, container);
        return container;
    }

    public static T FindControl<T>(Visual root, string name) where T : Control
    {
        return root.GetVisualDescendants().OfType<T>().First(p => p.Name == name);
    }

    public static Button FindButton(Visual root, string name)
    {
        return FindControl<Button>(root, name);
    }

    public static void Click(Button button)
    {
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, button));
    }
}
