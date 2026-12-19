using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using FzLib.Avalonia.Controls;
using FzLib.Text;
using Xunit;

namespace FzLib.Avalonia.Tests.Controls;

public class StringListEditorTests
{
    [AvaloniaFact]
    public void Constructor_ShouldUseExpectedDefaults()
    {
        StringListEditor editor = new StringListEditor();

        Assert.Equal(Dock.Right, editor.AddButtonPosition);
        Assert.Equal(0, editor.Columns);
        Assert.Null(editor.ItemsSource);
        Assert.Equal(ItemsControlLayout.HorizontalStack, editor.Layout);
        Assert.Equal(0, editor.Rows);
        Assert.Equal(8, editor.Spacing);
    }

    [AvaloniaFact]
    public void Properties_ShouldRoundTrip()
    {
        StringListEditor editor = new StringListEditor();
        ObservableStringList list = new ObservableStringList { "a" };

        editor.AddButtonPosition = Dock.Bottom;
        editor.Columns = 2;
        editor.ItemsSource = list;
        editor.Layout = ItemsControlLayout.UniformGrid;
        editor.Rows = 3;
        editor.Spacing = 4;

        Assert.Equal(Dock.Bottom, editor.AddButtonPosition);
        Assert.Equal(2, editor.Columns);
        Assert.Same(list, editor.ItemsSource);
        Assert.Equal(ItemsControlLayout.UniformGrid, editor.Layout);
        Assert.Equal(3, editor.Rows);
        Assert.Equal(4, editor.Spacing);
    }

    [AvaloniaFact]
    public void Template_ShouldFindPartsAndBindItemsSource()
    {
        ObservableStringList list = new ObservableStringList { "a", "b" };
        StringListEditor editor = new StringListEditor { ItemsSource = list };
        Window window = UiTestHelper.Show(editor, 300, 100);
        try
        {
            Button addButton = editor.GetVisualDescendants().OfType<Button>()
                .First(p => p.Name == "PART_AddButton");
            ItemsControl items = editor.GetVisualDescendants().OfType<ItemsControl>()
                .First(p => p.Name == "PART_Items");
            ScrollViewer scrollViewer = editor.GetVisualDescendants().OfType<ScrollViewer>()
                .First(p => p.Name == "PART_ScrollViewer");

            Assert.True(addButton.IsEnabled);
            Assert.Same(list, items.ItemsSource);
            Assert.NotNull(scrollViewer);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Template_WithoutItemsSource_ShouldDisableAddButton()
    {
        StringListEditor editor = new StringListEditor();
        Window window = UiTestHelper.Show(editor, 300, 100);
        try
        {
            Button addButton = editor.GetVisualDescendants().OfType<Button>()
                .First(p => p.Name == "PART_AddButton");

            Assert.False(addButton.IsEnabled);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void SettingItemsSourceAfterTemplate_ShouldEnableAddButton()
    {
        StringListEditor editor = new StringListEditor();
        Window window = UiTestHelper.Show(editor, 300, 100);
        try
        {
            Button addButton = editor.GetVisualDescendants().OfType<Button>()
                .First(p => p.Name == "PART_AddButton");
            Assert.False(addButton.IsEnabled);

            editor.ItemsSource = new ObservableStringList();
            UiTestHelper.Pump();

            Assert.True(addButton.IsEnabled);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void AddButtonClick_ShouldAppendANewItem()
    {
        ObservableStringList list = new ObservableStringList { "a" };
        StringListEditor editor = new StringListEditor { ItemsSource = list };
        Window window = UiTestHelper.Show(editor, 300, 100);
        try
        {
            Button addButton = editor.GetVisualDescendants().OfType<Button>()
                .First(p => p.Name == "PART_AddButton");

            UiTestHelper.Click(addButton);
            UiTestHelper.Pump();

            Assert.Equal(2, list.Count);
            Assert.Equal("新项目", list[1].Value);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void RemoveButtonClick_ShouldRemoveTheCorrespondingItem()
    {
        ObservableStringList list = new ObservableStringList { "a", "b" };
        StringListEditor editor = new StringListEditor { ItemsSource = list };
        Window window = UiTestHelper.Show(editor, 300, 100);
        try
        {
            Button removeButton = editor.GetVisualDescendants().OfType<Button>()
                .First(p => p.Name == "PART_RemoveButton");

            UiTestHelper.Click(removeButton);
            UiTestHelper.Pump();

            Assert.Single(list);
            Assert.Equal("b", list[0].Value);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void ItemTemplate_ShouldExposeEditableTextBoxForEachItem()
    {
        ObservableStringList list = new ObservableStringList { "a", "b" };
        StringListEditor editor = new StringListEditor { ItemsSource = list };
        Window window = UiTestHelper.Show(editor, 300, 100);
        try
        {
            TextBox[] textBoxes = editor.GetVisualDescendants().OfType<TextBox>()
                .Where(p => p.Name == "PART_TagTextBox")
                .ToArray();

            Assert.Equal(2, textBoxes.Length);
            Assert.Equal(new[] { "a", "b" }, textBoxes.Select(p => p.Text).OrderBy(p => p).ToArray());
        }
        finally
        {
            window.Close();
        }
    }
}
