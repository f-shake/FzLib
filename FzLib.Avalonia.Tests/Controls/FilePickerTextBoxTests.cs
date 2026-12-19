using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Platform.Storage;
using FzLib.Avalonia.Controls;
using Xunit;

namespace FzLib.Avalonia.Tests.Controls;

public class FilePickerTextBoxTests
{
    [AvaloniaFact]
    public void Constructor_ShouldLoadXamlAndUseExpectedDefaults()
    {
        FilePickerTextBox box = new FilePickerTextBox();

        Assert.False(box.AllowMultiple);
        Assert.Equal("浏览..", box.ButtonContent);
        Assert.Null(box.FileNames);
        Assert.Null(box.Label);
        Assert.Null(box.Title);
        Assert.Null(box.SaveFileDefaultExtension);
        Assert.Null(box.SaveFileSuggestedFileName);
        Assert.Null(box.SuggestedStartLocation);
        Assert.Null(box.ShowOverwritePrompt);
        Assert.Null(box.FileTypeFilter);
        Assert.Equal(FilePickerTextBox.PickerType.OpenFile, box.Type);
        Assert.NotNull(box.Content);
    }

    [AvaloniaFact]
    public void Properties_ShouldRoundTrip()
    {
        FilePickerTextBox box = new FilePickerTextBox();
        List<FilePickerFileType> filters = new List<FilePickerFileType>
        {
            new FilePickerFileType("文本") { Patterns = new[] { "*.txt" } }
        };

        box.AllowMultiple = true;
        box.ButtonContent = "选择";
        box.FileNames = "a.txt\nb.txt";
        box.Label = "文件";
        box.Title = "选择文件";
        box.SaveFileDefaultExtension = ".txt";
        box.SaveFileSuggestedFileName = "新建.txt";
        box.SuggestedStartLocation = "C:\\temp";
        box.ShowOverwritePrompt = false;
        box.FileTypeFilter = filters;
        box.Type = FilePickerTextBox.PickerType.SaveFile;

        Assert.True(box.AllowMultiple);
        Assert.Equal("选择", box.ButtonContent);
        Assert.Equal("a.txt\nb.txt", box.FileNames);
        Assert.Equal("文件", box.Label);
        Assert.Equal("选择文件", box.Title);
        Assert.Equal(".txt", box.SaveFileDefaultExtension);
        Assert.Equal("新建.txt", box.SaveFileSuggestedFileName);
        Assert.Equal("C:\\temp", box.SuggestedStartLocation);
        Assert.False(box.ShowOverwritePrompt);
        Assert.Same(filters, box.FileTypeFilter);
        Assert.Equal(FilePickerTextBox.PickerType.SaveFile, box.Type);
    }

    [AvaloniaFact]
    public void StringFileTypeFilter_ShouldBuildFiltersThroughTheConverter()
    {
        FilePickerTextBox box = new FilePickerTextBox();

        box.StringFileTypeFilter = "文本;*.txt,*.md;text/plain;public.text";

        FilePickerFileType filter = Assert.Single(box.FileTypeFilter);
        Assert.Equal("文本", filter.Name);
        Assert.Equal(new[] { "*.txt", "*.md" }, filter.Patterns);
        Assert.Equal(new[] { "text/plain" }, filter.MimeTypes);
        Assert.Equal(new[] { "public.text" }, filter.AppleUniformTypeIdentifiers);
    }

    [AvaloniaFact]
    public void StringFileTypeFilter_WithMultipleFilters_ShouldKeepOrder()
    {
        FilePickerTextBox box = new FilePickerTextBox();

        box.StringFileTypeFilter = "文本;*.txt;;|图片;*.png;image/png;";

        Assert.Equal(2, box.FileTypeFilter.Count);
        Assert.Equal("文本", box.FileTypeFilter[0].Name);
        Assert.Equal("图片", box.FileTypeFilter[1].Name);
        Assert.Equal(new[] { "image/png" }, box.FileTypeFilter[1].MimeTypes);
        Assert.Empty(box.FileTypeFilter[1].AppleUniformTypeIdentifiers);
    }

    [AvaloniaFact]
    public void StringFileTypeFilter_WithMalformedText_ShouldThrow()
    {
        FilePickerTextBox box = new FilePickerTextBox();

        Assert.ThrowsAny<System.Exception>(() => box.StringFileTypeFilter = "文本;*.txt");
    }

    [AvaloniaFact]
    public void DefaultButtonContent_ShouldBeUsedByTheInnerButton()
    {
        FilePickerTextBox box = new FilePickerTextBox();

        Grid grid = Assert.IsType<Grid>(box.Content);
        Button button = Assert.Single(grid.Children.OfType<Button>());

        Assert.Equal("浏览..", box.ButtonContent);
        Assert.Equal("浏览..", button.Content);
    }

    [AvaloniaFact]
    public void DragEnter_WithNonFileData_ShouldNotThrow()
    {
        FilePickerTextBox box = new FilePickerTextBox();
        var transfer = new DataTransfer();
        transfer.Add(DataTransferItem.CreateText("not a file"));
        var args = new DragEventArgs(
            DragDrop.DragEnterEvent,
            transfer,
            box,
            new Point(),
            KeyModifiers.None);

        Exception exception = Record.Exception(() => box.DragEnter(box, args));

        Assert.Null(exception);
        Assert.Equal(DragDropEffects.None, args.DragEffects);
    }
}
