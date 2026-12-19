using System;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using FzLib.Avalonia.Controls;
using Xunit;

namespace FzLib.Avalonia.Tests.Controls;

public class StackFormItemGroupTests
{
    [AvaloniaFact]
    public void Constructor_ShouldConfigureVerticalSpacingAndHideUntilLoaded()
    {
        StackFormItemGroup group = new StackFormItemGroup();

        Assert.Equal(8, group.Spacing);
        Assert.Equal(Orientation.Vertical, group.Orientation);
        Assert.Equal(0, group.Opacity);
        Assert.Equal(8, group.AutoUnifyLabelWidthsMarginRight);
        Assert.True(double.IsNaN(group.LabelWidth));
        Assert.True(group.IsVisible);
    }

    [AvaloniaFact]
    public void Loaded_ShouldRestoreTheOriginalOpacity()
    {
        StackFormItemGroup group = new StackFormItemGroup();
        Window window = UiTestHelper.Show(group);
        try
        {
            Assert.Equal(1, group.Opacity);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Loaded_WithFixedLabelWidth_ShouldNotChangeIt()
    {
        StackFormItemGroup group = new StackFormItemGroup { LabelWidth = 123 };
        Window window = UiTestHelper.Show(group);
        try
        {
            Assert.Equal(123, group.LabelWidth);
            Assert.Equal(1, group.Opacity);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(0.0)]
    [InlineData(-1.0)]
    public void Loaded_WithAutoUnifyDisabled_ShouldLeaveLabelWidthUnset(double marginRight)
    {
        StackFormItemGroup group = new StackFormItemGroup
        {
            AutoUnifyLabelWidthsMarginRight = marginRight
        };

        Window window = UiTestHelper.Show(group);
        try
        {
            Assert.True(double.IsNaN(group.LabelWidth));
            Assert.Equal(1, group.Opacity);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Loaded_WithNaNMarginRight_ShouldDisableAutoUnify()
    {
        StackFormItemGroup group = new StackFormItemGroup
        {
            AutoUnifyLabelWidthsMarginRight = double.NaN
        };

        Window window = UiTestHelper.Show(group);
        try
        {
            Assert.True(double.IsNaN(group.LabelWidth));
            Assert.Equal(1, group.Opacity);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Loaded_WithNoFormItems_ShouldLeaveLabelWidthUnsetButRestoreOpacity()
    {
        StackFormItemGroup group = new StackFormItemGroup();
        Window window = UiTestHelper.Show(group);
        try
        {
            Assert.True(double.IsNaN(group.LabelWidth));
            Assert.Equal(1, group.Opacity);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void OrientationGetter_ShouldAlwaysReturnVertical()
    {
        StackFormItemGroup group = new StackFormItemGroup();

        Assert.Equal(Orientation.Vertical, group.Orientation);
    }

    [AvaloniaFact]
    public void OrientationSetter_ShouldThrow()
    {
        StackFormItemGroup group = new StackFormItemGroup();

        Exception ex = Assert.Throws<Exception>(() => group.Orientation = Orientation.Horizontal);

        Assert.Contains("不支持修改Orientation", ex.Message);
        Assert.Equal(Orientation.Vertical, group.Orientation);
    }

    [AvaloniaFact]
    public void Properties_ShouldRoundTrip()
    {
        StackFormItemGroup group = new StackFormItemGroup();

        group.LabelWidth = 99;
        group.AutoUnifyLabelWidthsMarginRight = 12;

        Assert.Equal(99, group.LabelWidth);
        Assert.Equal(12, group.AutoUnifyLabelWidthsMarginRight);
    }

    [AvaloniaFact]
    public void Loaded_WithFormItems_ShouldUnifyTheirLabelWidths()
    {
        FormItem shortItem = new FormItem { Label = "A", Content = new TextBox() };
        FormItem longItem = new FormItem { Label = "一个相当长的标签", Content = new TextBox() };
        StackFormItemGroup group = new StackFormItemGroup();
        group.Children.Add(shortItem);
        group.Children.Add(longItem);

        Window window = UiTestHelper.Show(group, 500, 300);
        try
        {
            UiTestHelper.Pump();

            Assert.False(double.IsNaN(group.LabelWidth));
            Assert.True(group.LabelWidth > 8);
            Assert.Equal(group.LabelWidth, shortItem.LabelWidth);
            Assert.Equal(group.LabelWidth, longItem.LabelWidth);
        }
        finally
        {
            window.Close();
        }
    }
}
