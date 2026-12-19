using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using FzLib.Avalonia.Controls;
using Xunit;

namespace FzLib.Avalonia.Tests.Controls;

public class RadioButtonGroupTests
{
    [AvaloniaFact]
    public void Constructor_ShouldUseExpectedDefaults()
    {
        RadioButtonGroup group = new RadioButtonGroup();

        Assert.Equal(SelectionMode.Single | SelectionMode.AlwaysSelected, group.SelectionMode);
        Assert.Equal(ItemsControlLayout.HorizontalStack, group.Layout);
        Assert.Equal(0, group.Spacing);
        Assert.Equal(0, group.Columns);
        Assert.Equal(0, group.Rows);
        Assert.Empty(group.Items);
    }

    [AvaloniaFact]
    public void DefaultLayout_ShouldCreateAHorizontalStackPanel()
    {
        RadioButtonGroup group = new RadioButtonGroup();

        StackPanel panel = Assert.IsType<StackPanel>(group.ItemsPanel.Build());

        Assert.Equal(Orientation.Horizontal, panel.Orientation);
        Assert.Equal(0, panel.Spacing);
    }

    [AvaloniaFact]
    public void VerticalStackLayout_ShouldApplyOrientationAndSpacing()
    {
        RadioButtonGroup group = new RadioButtonGroup();

        group.Layout = ItemsControlLayout.VerticalStack;
        group.Spacing = 6;

        StackPanel panel = Assert.IsType<StackPanel>(group.ItemsPanel.Build());
        Assert.Equal(Orientation.Vertical, panel.Orientation);
        Assert.Equal(6, panel.Spacing);
    }

    [AvaloniaFact]
    public void HorizontalWrapLayout_ShouldCreateAWrapPanelWithBothSpacings()
    {
        RadioButtonGroup group = new RadioButtonGroup();

        group.Spacing = 5;
        group.Layout = ItemsControlLayout.HorizontalWrap;

        WrapPanel panel = Assert.IsType<WrapPanel>(group.ItemsPanel.Build());
        Assert.Equal(Orientation.Horizontal, panel.Orientation);
        Assert.Equal(5, panel.ItemSpacing);
        Assert.Equal(5, panel.LineSpacing);
    }

    [AvaloniaFact]
    public void VerticalWrapLayout_ShouldCreateAWrapPanelWithBothSpacings()
    {
        RadioButtonGroup group = new RadioButtonGroup();

        group.Spacing = 4;
        group.Layout = ItemsControlLayout.VerticalWrap;

        WrapPanel panel = Assert.IsType<WrapPanel>(group.ItemsPanel.Build());
        Assert.Equal(Orientation.Vertical, panel.Orientation);
        Assert.Equal(4, panel.ItemSpacing);
        Assert.Equal(4, panel.LineSpacing);
    }

    [AvaloniaFact]
    public void UniformGridLayout_ShouldApplyColumnsRowsAndSpacings()
    {
        RadioButtonGroup group = new RadioButtonGroup();

        group.Layout = ItemsControlLayout.UniformGrid;
        group.Spacing = 7;
        group.Columns = 3;
        group.Rows = 2;

        UniformGrid panel = Assert.IsType<UniformGrid>(group.ItemsPanel.Build());
        Assert.Equal(3, panel.Columns);
        Assert.Equal(2, panel.Rows);
        Assert.Equal(7, panel.ColumnSpacing);
        Assert.Equal(7, panel.RowSpacing);
    }

    [AvaloniaFact]
    public void Properties_ShouldRoundTrip()
    {
        RadioButtonGroup group = new RadioButtonGroup();

        group.Columns = 2;
        group.Rows = 4;
        group.Spacing = 9.5;
        group.Layout = ItemsControlLayout.HorizontalWrap;

        Assert.Equal(2, group.Columns);
        Assert.Equal(4, group.Rows);
        Assert.Equal(9.5, group.Spacing);
        Assert.Equal(ItemsControlLayout.HorizontalWrap, group.Layout);
    }

    [AvaloniaFact]
    public void ChangingSpacing_ShouldRebuildTheCurrentLayout()
    {
        RadioButtonGroup group = new RadioButtonGroup();
        group.Layout = ItemsControlLayout.VerticalWrap;

        group.Spacing = 12;

        WrapPanel panel = Assert.IsType<WrapPanel>(group.ItemsPanel.Build());
        Assert.Equal(Orientation.Vertical, panel.Orientation);
        Assert.Equal(12, panel.ItemSpacing);
        Assert.Equal(12, panel.LineSpacing);
    }

    [AvaloniaFact]
    public void SelectionMode_ShouldBeChangeable()
    {
        RadioButtonGroup group = new RadioButtonGroup();

        group.SelectionMode = SelectionMode.Multiple;

        Assert.Equal(SelectionMode.Multiple, group.SelectionMode);
    }
}
