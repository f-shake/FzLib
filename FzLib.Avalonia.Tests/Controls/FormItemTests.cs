using System;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using FzLib.Avalonia.Controls;
using Xunit;

namespace FzLib.Avalonia.Tests.Controls;

public class FormItemTests
{
    [AvaloniaFact]
    public void Constructor_ShouldUseExpectedDefaults()
    {
        FormItem item = new FormItem();

        Assert.Null(item.Content);
        Assert.Null(item.Label);
        Assert.Null(item.Header);
        Assert.Null(item.Description);
        Assert.Null(item.LabelTemplate);
        Assert.Null(item.HeaderTemplate);
        Assert.Null(item.DescriptionTemplate);
        Assert.True(double.IsNaN(item.LabelWidth));
    }

    [AvaloniaFact]
    public void Properties_ShouldRoundTrip()
    {
        FormItem item = new FormItem();
        TextBox content = new TextBox();
        object label = new object();
        object header = new object();
        object description = new object();

        item.Content = content;
        item.Label = label;
        item.Header = header;
        item.Description = description;
        item.LabelWidth = 123.5;

        Assert.Same(content, item.Content);
        Assert.Same(label, item.Label);
        Assert.Same(header, item.Header);
        Assert.Same(description, item.Description);
        Assert.Equal(123.5, item.LabelWidth);
    }

    [AvaloniaFact]
    public void LabelWidth_ShouldAcceptZeroAndNegativeValues()
    {
        FormItem item = new FormItem();

        item.LabelWidth = 0;
        Assert.Equal(0, item.LabelWidth);

        item.LabelWidth = -1;
        Assert.Equal(-1, item.LabelWidth);
    }

    [AvaloniaFact]
    public void LabelWidth_ShouldAcceptNaNToReEnableAutoSizing()
    {
        FormItem item = new FormItem { LabelWidth = 100 };

        item.LabelWidth = double.NaN;

        Assert.True(double.IsNaN(item.LabelWidth));
    }

    [AvaloniaFact]
    public void Template_ShouldApplyLabelAndHeaderAndDescription()
    {
        FormItem item = new FormItem
        {
            Label = "标签",
            Header = "标题",
            Description = "说明",
            LabelWidth = 150,
            Content = new TextBox()
        };

        Window window = UiTestHelper.Show(item, 400, 200);
        try
        {
            UiTestHelper.Pump();
            ContentPresenter label = item.GetVisualDescendants().OfType<ContentPresenter>()
                .First(p => p.Name == "PART_Label");
            ContentPresenter header = item.GetVisualDescendants().OfType<ContentPresenter>()
                .First(p => p.Name == "PART_Header");
            ContentPresenter description = item.GetVisualDescendants().OfType<ContentPresenter>()
                .First(p => p.Name == "PART_Description");

            Assert.Equal("标签", label.Content);
            Assert.Equal(150, label.Width);
            Assert.True(label.IsVisible);
            Assert.Equal("标题", header.Content);
            Assert.True(header.IsVisible);
            Assert.Equal("说明", description.Content);
            Assert.True(description.IsVisible);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Template_WithoutOptionalParts_ShouldHideTheirPresenters()
    {
        FormItem item = new FormItem { Content = new TextBox() };

        Window window = UiTestHelper.Show(item, 400, 200);
        try
        {
            UiTestHelper.Pump();
            ContentPresenter label = item.GetVisualDescendants().OfType<ContentPresenter>()
                .First(p => p.Name == "PART_Label");
            ContentPresenter header = item.GetVisualDescendants().OfType<ContentPresenter>()
                .First(p => p.Name == "PART_Header");
            ContentPresenter description = item.GetVisualDescendants().OfType<ContentPresenter>()
                .First(p => p.Name == "PART_Description");

            Assert.False(label.IsVisible);
            Assert.False(header.IsVisible);
            Assert.False(description.IsVisible);
        }
        finally
        {
            window.Close();
        }
    }
}
