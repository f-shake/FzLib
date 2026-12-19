using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using FzLib.Avalonia.Dialogs;
using FzLib.Avalonia.Tests.Controls;
using Xunit;

namespace FzLib.Avalonia.Tests.Dialogs;

public class DialogTemplateTests
{
    [AvaloniaFact]
    public void CheckBoxDialog_Template_ShouldConfigureButtonsAndSelectionState()
    {
        CheckDialogItem first = new CheckDialogItem("一");
        CheckBoxDialog dialog = new CheckBoxDialog("标题", "消息", new[] { first }, 1, 1);
        RecordingDialogContainer container = DialogTestHelper.AttachContainer(dialog);
        Window window = UiTestHelper.Show(dialog);
        try
        {
            Button primary = DialogTestHelper.FindButton(dialog, "PrimaryButton");
            Button secondary = DialogTestHelper.FindButton(dialog, "SecondaryButton");
            Button close = DialogTestHelper.FindButton(dialog, "CloseButton");

            Assert.Equal(DialogHost.OkButtonText, primary.Content);
            Assert.Equal(DialogHost.CancelButtonText, close.Content);
            Assert.False(primary.IsEnabled);
            Assert.Null(secondary.Content);
            Assert.False(secondary.IsVisible);

            first.IsChecked = true;
            UiTestHelper.Pump();
            Assert.True(primary.IsEnabled);

            DialogTestHelper.Click(primary);
            Assert.Equal(new object[] { true }, container.Results);

            DialogTestHelper.Click(close);
            Assert.Equal(new object[] { true, false }, container.Results);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void CheckBoxDialog_Template_ShouldDisablePrimaryWhenSelectionExceedsMaximum()
    {
        CheckDialogItem first = new CheckDialogItem("一");
        CheckDialogItem second = new CheckDialogItem("二");
        CheckBoxDialog dialog = new CheckBoxDialog("标题", "消息", new[] { first, second }, 0, 1);
        DialogTestHelper.AttachContainer(dialog);
        Window window = UiTestHelper.Show(dialog);
        try
        {
            Button primary = DialogTestHelper.FindButton(dialog, "PrimaryButton");
            Assert.True(primary.IsEnabled);

            first.IsChecked = true;
            UiTestHelper.Pump();
            Assert.True(primary.IsEnabled);

            second.IsChecked = true;
            UiTestHelper.Pump();
            Assert.False(primary.IsEnabled);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void InputDialog_Template_ShouldConfigureButtonsAndReturnText()
    {
        InputDialog dialog = new InputDialog("输入", "请输入", defaultText: "abc");
        RecordingDialogContainer container = DialogTestHelper.AttachContainer(dialog);
        Window window = UiTestHelper.Show(dialog);
        try
        {
            Button primary = DialogTestHelper.FindButton(dialog, "PrimaryButton");
            Button close = DialogTestHelper.FindButton(dialog, "CloseButton");
            TextBox textBox = dialog.GetVisualDescendants().OfType<TextBox>().First();

            Assert.Equal(DialogHost.OkButtonText, primary.Content);
            Assert.Equal(DialogHost.CancelButtonText, close.Content);
            Assert.True(primary.IsEnabled);
            Assert.Equal("abc", textBox.Text);

            DialogTestHelper.Click(primary);
            Assert.Equal(new object[] { "abc" }, container.Results);

            DialogTestHelper.Click(close);
            Assert.Equal(new object[] { "abc", null }, container.Results);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void InputDialog_Template_ShouldRunValidationsWhenTextChanges()
    {
        InputDialog dialog = new InputDialog("输入", "请输入", defaultText: "ok",
            validations: new Func<string, ValidationResult>[]
            {
                text => string.IsNullOrWhiteSpace(text)
                    ? ValidationResult.Error("不能为空")
                    : ValidationResult.Valid()
            });
        DialogTestHelper.AttachContainer(dialog);
        Window window = UiTestHelper.Show(dialog);
        try
        {
            Button primary = DialogTestHelper.FindButton(dialog, "PrimaryButton");
            TextBox textBox = dialog.GetVisualDescendants().OfType<TextBox>().First();

            Assert.True(dialog.IsPrimaryButtonEnabled);
            Assert.True(primary.IsEnabled);

            textBox.Text = "   ";
            UiTestHelper.Pump();
            Assert.False(dialog.IsPrimaryButtonEnabled);
            Assert.False(primary.IsEnabled);

            textBox.Text = "again";
            UiTestHelper.Pump();
            Assert.True(dialog.IsPrimaryButtonEnabled);
            Assert.True(primary.IsEnabled);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void InputDialog_Template_WithInvalidInitialText_ShouldDisablePrimaryButton()
    {
        InputDialog dialog = new InputDialog("输入", "请输入", defaultText: "",
            validations: new Func<string, ValidationResult>[]
            {
                text => string.IsNullOrWhiteSpace(text)
                    ? ValidationResult.Error("不能为空")
                    : ValidationResult.Valid()
            });
        DialogTestHelper.AttachContainer(dialog);
        Window window = UiTestHelper.Show(dialog);
        try
        {
            Button primary = DialogTestHelper.FindButton(dialog, "PrimaryButton");

            Assert.False(dialog.IsPrimaryButtonEnabled);
            Assert.False(primary.IsEnabled);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void InputDialog_Template_WithNoValidations_ShouldKeepPrimaryButtonEnabled()
    {
        InputDialog dialog = new InputDialog("输入", "请输入", defaultText: "");
        DialogTestHelper.AttachContainer(dialog);
        Window window = UiTestHelper.Show(dialog);
        try
        {
            Button primary = DialogTestHelper.FindButton(dialog, "PrimaryButton");

            Assert.True(dialog.IsPrimaryButtonEnabled);
            Assert.True(primary.IsEnabled);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void SelectItemDialog_Template_ShouldShowExtraButtonAndInvokeItsCommand()
    {
        int commandInvoked = 0;
        SelectDialogItem item = new SelectDialogItem("一");
        SelectItemDialog dialog = new SelectItemDialog("标题", "消息", new[] { item }, "额外按钮",
            () => commandInvoked++);
        RecordingDialogContainer container = DialogTestHelper.AttachContainer(dialog);
        Window window = UiTestHelper.Show(dialog);
        try
        {
            Button secondary = DialogTestHelper.FindButton(dialog, "SecondaryButton");
            Button close = DialogTestHelper.FindButton(dialog, "CloseButton");

            Assert.Equal("额外按钮", secondary.Content);
            Assert.True(secondary.IsVisible);
            Assert.Equal(DialogHost.CancelButtonText, close.Content);

            DialogTestHelper.Click(secondary);
            Assert.Equal(1, commandInvoked);
            Assert.Equal(new object[] { null }, container.Results);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void SelectItemDialog_Template_WithoutExtraButton_ShouldHideSecondaryButton()
    {
        SelectDialogItem item = new SelectDialogItem("一");
        SelectItemDialog dialog = new SelectItemDialog("标题", "消息", new[] { item });
        DialogTestHelper.AttachContainer(dialog);
        Window window = UiTestHelper.Show(dialog);
        try
        {
            Button secondary = DialogTestHelper.FindButton(dialog, "SecondaryButton");

            Assert.Null(secondary.Content);
            Assert.False(secondary.IsVisible);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void SelectItemDialog_SelectingAnItem_ShouldInvokeActionAndCloseWithIndex()
    {
        int selectedIndex = 0;
        SelectDialogItem first = new SelectDialogItem("一");
        SelectDialogItem second = new SelectDialogItem("二", null, () => selectedIndex = 2);
        SelectItemDialog dialog = new SelectItemDialog("标题", "消息", new[] { first, second });
        RecordingDialogContainer container = DialogTestHelper.AttachContainer(dialog);
        Window window = UiTestHelper.Show(dialog);
        try
        {
            ListBox listBox = DialogTestHelper.FindControl<ListBox>(dialog, "PART_ListBox");

            listBox.SelectedIndex = 1;
            UiTestHelper.Pump();

            Assert.Equal(2, selectedIndex);
            Assert.Equal(new object[] { 1 }, container.Results);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void SelectItemDialog_CloseButton_ShouldCloseWithNull()
    {
        int commandInvoked = 0;
        SelectDialogItem item = new SelectDialogItem("一");
        SelectItemDialog dialog = new SelectItemDialog("标题", "消息", new[] { item }, "额外按钮",
            () => commandInvoked++);
        RecordingDialogContainer container = DialogTestHelper.AttachContainer(dialog);
        Window window = UiTestHelper.Show(dialog);
        try
        {
            Button close = DialogTestHelper.FindButton(dialog, "CloseButton");

            DialogTestHelper.Click(close);

            Assert.Equal(0, commandInvoked);
            Assert.Equal(new object[] { null }, container.Results);
        }
        finally
        {
            window.Close();
        }
    }
}
