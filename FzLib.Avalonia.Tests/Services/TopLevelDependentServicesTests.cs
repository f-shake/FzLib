using System;
using Avalonia.Headless.XUnit;
using Avalonia.Platform.Storage;
using FzLib.Avalonia.Services;
using Xunit;

namespace FzLib.Avalonia.Tests.Services;

public class TopLevelDependentServicesTests
{
    [AvaloniaFact]
    public void ClipboardService_WithoutMainTopLevel_ShouldThrowWhenAccessingClipboard()
    {
        Assert.Null(global::Avalonia.Application.Current.ApplicationLifetime);
        ClipboardService service = new ClipboardService();

        InvalidOperationException ex = Assert.Throws<InvalidOperationException>(() => { _ = service.Clipboard; });

        Assert.Contains("找不到剪贴板", ex.Message);
    }

    [AvaloniaFact]
    public void StorageProviderService_WithoutMainTopLevel_ShouldThrowForAllCapabilities()
    {
        Assert.Null(global::Avalonia.Application.Current.ApplicationLifetime);
        StorageProviderService service = new StorageProviderService();

        Assert.Contains("找不到存储提供程序",
            Assert.Throws<InvalidOperationException>(() => { _ = service.CanOpen; }).Message);
        Assert.Contains("找不到存储提供程序",
            Assert.Throws<InvalidOperationException>(() => { _ = service.CanSave; }).Message);
        Assert.Contains("找不到存储提供程序",
            Assert.Throws<InvalidOperationException>(() => { _ = service.CanPickFolder; }).Message);
    }

    [AvaloniaFact]
    public void StorageProviderService_CreatePickerBuilder_ShouldNotRequireATopLevel()
    {
        StorageProviderService service = new StorageProviderService();

        IStorageProviderServicePickerBuilder builder = service.CreatePickerBuilder();

        FilePickerOptionsBuilder concrete = Assert.IsType<FilePickerOptionsBuilder>(builder);
        builder.Title("选择文件").AddFilter("文本", "txt").AllowMultiple(true);
        FilePickerOpenOptions options = concrete.BuildOpenOptions();
        Assert.Equal("选择文件", options.Title);
        Assert.True(options.AllowMultiple);
        FilePickerFileType filter = Assert.Single(options.FileTypeFilter);
        Assert.Equal("*.txt", Assert.Single(filter.Patterns));
    }
}
