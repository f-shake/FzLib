using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using FzLib.Avalonia.Controls;
using Xunit;

namespace FzLib.Avalonia.Tests.Controls;

public class WrapFormItemGroupTests
{
    [AvaloniaFact]
    public void Constructor_ShouldUseExpectedDefaults()
    {
        WrapFormItemGroup group = new WrapFormItemGroup();

        Assert.Equal(16, group.HorizontalSpacing);
        Assert.Equal(8, group.VerticalSpacing);
        Assert.Equal(new Thickness(0, 0, 16, 8), group.ItemMargin);
        Assert.True(double.IsNaN(group.LabelWidth));
        Assert.Equal(Orientation.Horizontal, group.Orientation);
        Assert.Empty(group.Children);
    }

    [AvaloniaFact]
    public void OrientationSetter_ShouldThrow()
    {
        WrapFormItemGroup group = new WrapFormItemGroup();

        Exception ex = Assert.Throws<Exception>(() => group.Orientation = Orientation.Vertical);

        Assert.Contains("不支持修改Orientation", ex.Message);
        Assert.Equal(Orientation.Horizontal, group.Orientation);
    }

    [AvaloniaFact]
    public void Properties_ShouldRoundTrip()
    {
        WrapFormItemGroup group = new WrapFormItemGroup();

        group.HorizontalSpacing = 3;
        group.VerticalSpacing = 4;
        group.ItemMargin = new Thickness(1, 2, 3, 4);
        group.LabelWidth = 7;

        Assert.Equal(3, group.HorizontalSpacing);
        Assert.Equal(4, group.VerticalSpacing);
        Assert.Equal(new Thickness(1, 2, 3, 4), group.ItemMargin);
        Assert.Equal(7, group.LabelWidth);
    }

    [AvaloniaFact]
    public void Loaded_ShouldWrapChildrenAndApplySpacingMargins()
    {
        Border first = new Border { Width = 40, Height = 10 };
        Border second = new Border { Width = 40, Height = 10 };
        Border third = new Border { Width = 40, Height = 10 };
        WrapFormItemGroup group = new WrapFormItemGroup { Width = 150 };
        group.Children.Add(first);
        group.Children.Add(second);
        group.Children.Add(third);

        Window window = UiTestHelper.Show(group, 300, 300);
        try
        {
            UiTestHelper.Pump();

            Assert.Equal(new Thickness(0, 0, 16, 8), first.Margin);
            Assert.Equal(new Thickness(0, 0, 16, 8), second.Margin);
            Assert.Equal(new Thickness(0, 0, 16, 0), third.Margin);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Loaded_WithCustomSpacings_ShouldUseThemInChildMargins()
    {
        Border first = new Border { Width = 40, Height = 10 };
        Border second = new Border { Width = 40, Height = 10 };
        Border third = new Border { Width = 40, Height = 10 };
        WrapFormItemGroup group = new WrapFormItemGroup
        {
            Width = 100,
            HorizontalSpacing = 10,
            VerticalSpacing = 4
        };
        group.Children.Add(first);
        group.Children.Add(second);
        group.Children.Add(third);

        Window window = UiTestHelper.Show(group, 300, 300);
        try
        {
            UiTestHelper.Pump();

            Assert.Equal(new Thickness(0, 0, 10, 4), first.Margin);
            Assert.Equal(new Thickness(0, 0, 10, 4), second.Margin);
            Assert.Equal(new Thickness(0, 0, 10, 0), third.Margin);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Loaded_ShouldNotWrapWhenChildrenFitOnASingleRow()
    {
        Border first = new Border { Width = 20, Height = 10 };
        Border second = new Border { Width = 20, Height = 10 };
        WrapFormItemGroup group = new WrapFormItemGroup { Width = 200 };
        group.Children.Add(first);
        group.Children.Add(second);

        Window window = UiTestHelper.Show(group, 300, 300);
        try
        {
            UiTestHelper.Pump();

            Assert.Equal(new Thickness(0, 0, 16, 0), first.Margin);
            Assert.Equal(new Thickness(0, 0, 16, 0), second.Margin);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Loaded_WithOriginalMargins_ShouldUseFullOccupiedWidthWhenWrapping()
    {
        Border first = new Border { Width = 40, Height = 10, Margin = new Thickness(30, 0, 40, 0) };
        Border second = new Border { Width = 40, Height = 10 };
        Border third = new Border { Width = 40, Height = 10 };
        WrapFormItemGroup group = new WrapFormItemGroup { Width = 150 };
        group.Children.Add(first);
        group.Children.Add(second);
        group.Children.Add(third);

        Window window = UiTestHelper.Show(group, 300, 300);
        try
        {
            UiTestHelper.Pump();

            Assert.Equal(new Thickness(30, 0, 56, 8), first.Margin);
            Assert.Equal(new Thickness(0, 0, 16, 0), second.Margin);
            Assert.Equal(new Thickness(0, 0, 16, 0), third.Margin);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void ExternalMarginChange_ShouldBecomeNewOriginalMargin()
    {
        Border first = new Border { Width = 40, Height = 10 };
        WrapFormItemGroup group = new WrapFormItemGroup { Width = 200 };
        group.Children.Add(first);

        Window window = UiTestHelper.Show(group, 300, 300);
        try
        {
            UiTestHelper.Pump();
            first.Margin = new Thickness(0, 0, 30, 0);

            group.HorizontalSpacing = 10;
            UiTestHelper.Pump();

            Assert.Equal(new Thickness(0, 0, 40, 0), first.Margin);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void ItemMargin_ShouldBeUsedForChildMargins()
    {
        Border first = new Border { Width = 40, Height = 10 };
        WrapFormItemGroup group = new WrapFormItemGroup
        {
            Width = 150,
            ItemMargin = new Thickness(0, 0, 50, 50)
        };
        group.Children.Add(first);

        Window window = UiTestHelper.Show(group, 300, 300);
        try
        {
            UiTestHelper.Pump();

            Assert.Equal(50, first.Margin.Right);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void ChangingSpacingAfterLoad_ShouldUpdateChildMargins()
    {
        Border first = new Border { Width = 40, Height = 10 };
        WrapFormItemGroup group = new WrapFormItemGroup
        {
            Width = 200
        };
        group.Children.Add(first);

        Window window = UiTestHelper.Show(group, 300, 300);
        try
        {
            UiTestHelper.Pump();
            Assert.Equal(new Thickness(0, 0, 16, 0), first.Margin);

            group.HorizontalSpacing = 6;
            UiTestHelper.Pump();

            Assert.Equal(new Thickness(0, 0, 6, 0), first.Margin);
        }
        finally
        {
            window.Close();
        }
    }
}
