using System;
using System.Collections.Generic;
using Avalonia.Headless.XUnit;
using FzLib.Avalonia.Dialogs;
using Xunit;

namespace FzLib.Avalonia.Tests.Dialogs;

public class CheckBoxDialogTests
{
    [AvaloniaFact]
    public void Constructor_ShouldSetTitleAndContent()
    {
        CheckBoxDialog dialog = new CheckBoxDialog("选择项目", "请选择", Array.Empty<CheckDialogItem>());

        Assert.Equal("选择项目", dialog.Title);
        Assert.NotNull(dialog.Content);
    }

    [AvaloniaFact]
    public void PrimaryButton_ShouldBeEnabledOnlyWithinMinAndMaxCounts()
    {
        CheckDialogItem first = new CheckDialogItem("一");
        CheckDialogItem second = new CheckDialogItem("二");
        CheckBoxDialog dialog = new CheckBoxDialog("标题", "消息", new[] { first, second }, 1, 1);

        Assert.False(dialog.IsPrimaryButtonEnabled);

        first.IsChecked = true;
        Assert.True(dialog.IsPrimaryButtonEnabled);

        second.IsChecked = true;
        Assert.False(dialog.IsPrimaryButtonEnabled);

        first.IsChecked = false;
        Assert.True(dialog.IsPrimaryButtonEnabled);

        second.IsChecked = false;
        Assert.False(dialog.IsPrimaryButtonEnabled);
    }

    [AvaloniaFact]
    public void PrimaryButton_WithMinimumZero_ShouldBeEnabledWithNoSelection()
    {
        CheckDialogItem first = new CheckDialogItem("一");
        CheckDialogItem second = new CheckDialogItem("二");
        CheckBoxDialog dialog = new CheckBoxDialog("标题", "消息", new[] { first, second }, 0, 1);

        Assert.True(dialog.IsPrimaryButtonEnabled);

        first.IsChecked = true;
        Assert.True(dialog.IsPrimaryButtonEnabled);

        second.IsChecked = true;
        Assert.False(dialog.IsPrimaryButtonEnabled);
    }

    [AvaloniaFact]
    public void PrimaryButton_ShouldTrackItemsCheckedBeforeDialogCreation()
    {
        CheckDialogItem first = new CheckDialogItem("一", null, true, true);
        CheckDialogItem second = new CheckDialogItem("二");

        CheckBoxDialog dialog = new CheckBoxDialog("标题", "消息", new[] { first, second }, 1, 1);

        Assert.True(dialog.IsPrimaryButtonEnabled);
    }

    [AvaloniaFact]
    public void Constructor_ShouldRejectNegativeMinimum()
    {
        ArgumentException ex = Assert.Throws<ArgumentException>(() =>
            new CheckBoxDialog("标题", "消息", Array.Empty<CheckDialogItem>(), -1));

        Assert.Equal("minCheckCount", ex.ParamName);
    }

    [AvaloniaFact]
    public void Constructor_ShouldRejectNegativeMaximum()
    {
        ArgumentException ex = Assert.Throws<ArgumentException>(() =>
            new CheckBoxDialog("标题", "消息", Array.Empty<CheckDialogItem>(), 0, -1));

        Assert.Equal("maxCheckCount", ex.ParamName);
    }

    [AvaloniaFact]
    public void Constructor_ShouldRejectMaximumSmallerThanMinimum()
    {
        ArgumentException ex = Assert.Throws<ArgumentException>(() =>
            new CheckBoxDialog("标题", "消息", Array.Empty<CheckDialogItem>(), 2, 1));

        Assert.Equal("maxCheckCount", ex.ParamName);
    }

    [AvaloniaFact]
    public void Constructor_ShouldAllowMaximumEqualToMinimum()
    {
        CheckDialogItem item = new CheckDialogItem("一");
        CheckBoxDialog dialog = new CheckBoxDialog("标题", "消息", new[] { item }, 1, 1);

        Assert.False(dialog.IsPrimaryButtonEnabled);

        item.IsChecked = true;
        Assert.True(dialog.IsPrimaryButtonEnabled);
    }

    [AvaloniaFact]
    public void UncheckedToChecked_ShouldNotifyDialog()
    {
        CheckDialogItem item = new CheckDialogItem("一");
        CheckBoxDialog dialog = new CheckBoxDialog("标题", "消息", new List<CheckDialogItem> { item }, 1);

        Assert.False(dialog.IsPrimaryButtonEnabled);
        item.IsChecked = true;
        Assert.True(dialog.IsPrimaryButtonEnabled);
    }
}
