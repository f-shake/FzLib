using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Avalonia.Platform.Storage;
using FzLib.Avalonia.Services;
using Xunit;

namespace FzLib.Avalonia.Tests.Services;

public class FilePickerOptionsBuilderTests
{
    [Fact]
    public void Create_ShouldReturnAChainableBuilder()
    {
        IFilePickerOptionsBuilder builder = FilePickerOptionsBuilder.Create();

        Assert.NotNull(builder);
        Assert.IsAssignableFrom<IStorageProviderServicePickerBuilder>(builder);
    }

    [Fact]
    public void BuildOptions_WithNoConfiguration_ShouldUseExpectedDefaults()
    {
        IFilePickerOptionsBuilder builder = FilePickerOptionsBuilder.Create();

        FilePickerOpenOptions open = builder.BuildOpenOptions();
        Assert.Null(open.Title);
        Assert.False(open.AllowMultiple);
        Assert.NotNull(open.FileTypeFilter);
        Assert.Empty(open.FileTypeFilter);
        Assert.Null(open.SuggestedFileName);
        Assert.Null(open.SuggestedStartLocation);

        FilePickerSaveOptions save = builder.BuildSaveOptions();
        Assert.Null(save.Title);
        Assert.NotNull(save.FileTypeChoices);
        Assert.Empty(save.FileTypeChoices);
        Assert.Null(save.SuggestedFileName);
        Assert.True(save.ShowOverwritePrompt);
        Assert.Null(save.SuggestedStartLocation);

        FolderPickerOpenOptions folder = builder.BuildFolderOptions();
        Assert.Null(folder.Title);
        Assert.Null(folder.SuggestedStartLocation);
        Assert.False(folder.AllowMultiple);
    }

    [Fact]
    public void ConfiguredMetadata_ShouldBeAppliedToOpenSaveAndFolderOptions()
    {
        IStorageFolder startLocation = StubProxy.Create<IStorageFolder>();
        IFilePickerOptionsBuilder builder = FilePickerOptionsBuilder.Create();
        string title = "选择一个文件";
        string fileName = "示例.txt";

        builder
            .Title(title)
            .SuggestedStartLocation(startLocation)
            .SuggestedFileName(fileName)
            .AllowMultiple(true);

        FilePickerOpenOptions open = builder.BuildOpenOptions();
        Assert.Equal(title, open.Title);
        Assert.Same(startLocation, open.SuggestedStartLocation);
        Assert.Equal(fileName, open.SuggestedFileName);
        Assert.True(open.AllowMultiple);

        FilePickerSaveOptions save = builder.BuildSaveOptions();
        Assert.Equal(title, save.Title);
        Assert.Same(startLocation, save.SuggestedStartLocation);
        Assert.Equal(fileName, save.SuggestedFileName);

        FolderPickerOpenOptions folder = builder.BuildFolderOptions();
        Assert.Equal(title, folder.Title);
        Assert.Same(startLocation, folder.SuggestedStartLocation);
        Assert.True(folder.AllowMultiple);
    }

    [Fact]
    public void AllowMultiple_ShouldUpdateOpenOptions()
    {
        IFilePickerOptionsBuilder builder = FilePickerOptionsBuilder.Create();

        builder.AllowMultiple(true);
        Assert.True(builder.BuildOpenOptions().AllowMultiple);

        builder.AllowMultiple(false);
        Assert.False(builder.BuildOpenOptions().AllowMultiple);
    }

    [Fact]
    public void AddFilter_WithExtensions_ShouldConvertThemToWildcardPatterns()
    {
        IFilePickerOptionsBuilder builder = FilePickerOptionsBuilder.Create();

        builder.AddFilter("文本文件", "txt", ".md", "json", "", " ");

        FilePickerOpenOptions options = builder.BuildOpenOptions();
        FilePickerFileType filter = Assert.Single(options.FileTypeFilter);
        Assert.Equal("文本文件", filter.Name);
        Assert.Equal(new[] { "*.txt", "*.md", "*.json" }, filter.Patterns);
    }

    [Fact]
    public void AddFilter_WithExtensionContainingSurroundingWhitespace_ShouldTrimIt()
    {
        IFilePickerOptionsBuilder builder = FilePickerOptionsBuilder.Create();

        builder.AddFilter("JSON", "  .json  ");

        FilePickerFileType filter = Assert.Single(builder.BuildOpenOptions().FileTypeFilter);
        Assert.Equal(new[] { "*.json" }, filter.Patterns);
    }

    [Fact]
    public void AddFilter_WithExtensions_ShouldBeReusedBySaveOptions()
    {
        IFilePickerOptionsBuilder builder = FilePickerOptionsBuilder.Create();

        builder.AddFilter("图片", "png", "jpg");

        FilePickerFileType filter = Assert.Single(builder.BuildSaveOptions().FileTypeChoices);
        Assert.Equal("图片", filter.Name);
        Assert.Equal(new[] { "*.png", "*.jpg" }, filter.Patterns);
    }

    [Fact]
    public void AddMultipleFilters_ShouldPreserveOrder()
    {
        IFilePickerOptionsBuilder builder = FilePickerOptionsBuilder.Create();

        builder.AddFilter("文本", "txt").AddFilter("图片", "png").AddAllFilesFilter("所有");

        FilePickerOpenOptions options = builder.BuildOpenOptions();
        Assert.Equal(new[] { "文本", "图片", "所有" }, options.FileTypeFilter.Select(p => p.Name));
    }

    [Fact]
    public void AddFilter_WithNullName_ShouldThrowArgumentException()
    {
        IFilePickerOptionsBuilder builder = FilePickerOptionsBuilder.Create();

        ArgumentException ex = Assert.Throws<ArgumentException>(() => builder.AddFilter(null, "txt"));

        Assert.Equal("name", ex.ParamName);
        Assert.Empty(builder.BuildOpenOptions().FileTypeFilter);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void AddFilter_WithBlankName_ShouldThrowArgumentException(string name)
    {
        IFilePickerOptionsBuilder builder = FilePickerOptionsBuilder.Create();

        ArgumentException ex = Assert.Throws<ArgumentException>(() => builder.AddFilter(name, "txt"));

        Assert.Equal("name", ex.ParamName);
        Assert.Empty(builder.BuildOpenOptions().FileTypeFilter);
    }

    [Fact]
    public void AddFilter_WithNoExtensions_ShouldThrowArgumentException()
    {
        IFilePickerOptionsBuilder builder = FilePickerOptionsBuilder.Create();

        ArgumentException ex = Assert.Throws<ArgumentException>(() => builder.AddFilter("空", Array.Empty<string>()));

        Assert.Equal("name", ex.ParamName);
    }

    [Fact]
    public void AddFilter_WhenAllExtensionsAreBlank_ShouldThrowArgumentException()
    {
        IFilePickerOptionsBuilder builder = FilePickerOptionsBuilder.Create();

        ArgumentException ex = Assert.Throws<ArgumentException>(() => builder.AddFilter("空", " ", ""));

        Assert.Equal("name", ex.ParamName);
    }

    [Fact]
    public void AddFilter_WithRawPatterns_ShouldStorePatternsMimeTypesAndUniformTypeIdentifiers()
    {
        IFilePickerOptionsBuilder builder = FilePickerOptionsBuilder.Create();
        string[] patterns = { "*.png", "*.jpg" };
        string[] mimeTypes = { "image/png", "image/jpeg" };
        string[] utis = { "public.png", "public.jpeg" };

        builder.AddFilter("图片", patterns, utis, mimeTypes);

        FilePickerFileType filter = Assert.Single(builder.BuildOpenOptions().FileTypeFilter);
        Assert.Equal("图片", filter.Name);
        Assert.Equal(patterns, filter.Patterns);
        Assert.Equal(mimeTypes, filter.MimeTypes);
        Assert.Equal(utis, filter.AppleUniformTypeIdentifiers);
    }

    [Fact]
    public void AddFilter_WithRawPatterns_WithoutMimeTypesAndUtis_ShouldLeaveThemNull()
    {
        IFilePickerOptionsBuilder builder = FilePickerOptionsBuilder.Create();

        builder.AddFilter("自定义", (IReadOnlyList<string>)new[] { "*.foo" });

        FilePickerFileType filter = Assert.Single(builder.BuildOpenOptions().FileTypeFilter);
        Assert.Equal(new[] { "*.foo" }, filter.Patterns);
        Assert.Null(filter.MimeTypes);
        Assert.Null(filter.AppleUniformTypeIdentifiers);
    }

    [Fact]
    public void AddFilter_WithNullExtensions_ShouldThrowArgumentException()
    {
        IFilePickerOptionsBuilder builder = FilePickerOptionsBuilder.Create();

        Assert.Throws<ArgumentException>(() => builder.AddFilter("无效", (string[])null));
    }

    [Fact]
    public void AddFilter_WithNullPatterns_ShouldThrowArgumentException()
    {
        IFilePickerOptionsBuilder builder = FilePickerOptionsBuilder.Create();

        Assert.Throws<ArgumentException>(() => builder.AddFilter("无效", (IReadOnlyList<string>)null));
    }

    [Fact]
    public void AddFilter_WithEmptyPatterns_ShouldThrowArgumentException()
    {
        IFilePickerOptionsBuilder builder = FilePickerOptionsBuilder.Create();

        Assert.Throws<ArgumentException>(() =>
            builder.AddFilter("无效", Array.Empty<string>(), null, null));
    }

    [Theory]
    [InlineData("txt")]
    [InlineData(".txt")]
    [InlineData("*txt")]
    [InlineData("*")]
    public void AddFilter_WithInvalidRawPattern_ShouldThrowArgumentException(string pattern)
    {
        IFilePickerOptionsBuilder builder = FilePickerOptionsBuilder.Create();

        Assert.Throws<ArgumentException>(() =>
            builder.AddFilter("无效", new[] { pattern }, null, null));
    }

    [Fact]
    public void AddFilter_WithBlankRawPattern_ShouldThrowArgumentException()
    {
        IFilePickerOptionsBuilder builder = FilePickerOptionsBuilder.Create();

        Assert.Throws<ArgumentException>(() =>
            builder.AddFilter("无效", new[] { "*.txt", " " }, null, null));
    }

    [Fact]
    public void AddAllFilesFilter_ShouldAddAllFilesFileTypeWithDefaultName()
    {
        IFilePickerOptionsBuilder builder = FilePickerOptionsBuilder.Create();

        builder.AddAllFilesFilter();

        FilePickerFileType filter = Assert.Single(builder.BuildOpenOptions().FileTypeFilter);
        Assert.Equal("全部文件", filter.Name);
        Assert.Equal(FilePickerFileTypes.All.Patterns, filter.Patterns);
        Assert.Equal(FilePickerFileTypes.All.MimeTypes, filter.MimeTypes);
        Assert.Equal(FilePickerFileTypes.All.AppleUniformTypeIdentifiers, filter.AppleUniformTypeIdentifiers);
    }

    [Fact]
    public void AddAllFilesFilter_WithCustomName_ShouldUseThatName()
    {
        IFilePickerOptionsBuilder builder = FilePickerOptionsBuilder.Create();

        builder.AddAllFilesFilter("任意文件");

        FilePickerFileType filter = Assert.Single(builder.BuildOpenOptions().FileTypeFilter);
        Assert.Equal("任意文件", filter.Name);
    }

    [Fact]
    public void AddAllFilesFilter_WithNullName_ShouldThrowArgumentException()
    {
        IFilePickerOptionsBuilder builder = FilePickerOptionsBuilder.Create();

        Assert.Throws<ArgumentException>(() => builder.AddAllFilesFilter(null));
    }

    [Fact]
    public void AddFilter_ShouldReturnTheSameBuilderForChaining()
    {
        IFilePickerOptionsBuilder builder = FilePickerOptionsBuilder.Create();

        Assert.Same(builder, builder.AddFilter("文本", "txt"));
        Assert.Same(builder, builder.AddAllFilesFilter());
        Assert.Same(builder, builder.Title("标题"));
        Assert.Same(builder, builder.AllowMultiple());
        Assert.Same(builder, builder.ShowOverwritePrompt());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Title_WithBlankText_ShouldThrowArgumentExceptionAndKeepPreviousValue(string title)
    {
        IFilePickerOptionsBuilder builder = FilePickerOptionsBuilder.Create();
        builder.Title("原标题");

        ArgumentException ex = Assert.Throws<ArgumentException>(() => builder.Title(title));

        Assert.Equal("title", ex.ParamName);
        Assert.Equal("原标题", builder.BuildOpenOptions().Title);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void SuggestedFileName_WithBlankName_ShouldThrowArgumentExceptionAndKeepPreviousValue(string name)
    {
        IFilePickerOptionsBuilder builder = FilePickerOptionsBuilder.Create();
        builder.SuggestedFileName("原文件名.txt");

        ArgumentException ex = Assert.Throws<ArgumentException>(() => builder.SuggestedFileName(name));

        Assert.Equal("name", ex.ParamName);
        Assert.Equal("原文件名.txt", builder.BuildSaveOptions().SuggestedFileName);
    }

    [Fact]
    public void SuggestedStartLocation_WithNull_ShouldThrowArgumentNullException()
    {
        IFilePickerOptionsBuilder builder = FilePickerOptionsBuilder.Create();

        ArgumentNullException ex = Assert.Throws<ArgumentNullException>(() => builder.SuggestedStartLocation(null));

        Assert.Equal("folder", ex.ParamName);
    }

    [Fact]
    public void ShowOverwritePrompt_ShouldOnlyAffectSaveOptions()
    {
        IFilePickerOptionsBuilder builder = FilePickerOptionsBuilder.Create();

        builder.ShowOverwritePrompt(false);
        Assert.False(builder.BuildSaveOptions().ShowOverwritePrompt);

        builder.ShowOverwritePrompt();
        Assert.True(builder.BuildSaveOptions().ShowOverwritePrompt);
    }

    [Fact]
    public void BuildMethods_ShouldReturnIndependentOptionObjects()
    {
        IFilePickerOptionsBuilder builder = FilePickerOptionsBuilder.Create();

        FilePickerOpenOptions first = builder.BuildOpenOptions();
        FilePickerOpenOptions second = builder.BuildOpenOptions();
        FilePickerSaveOptions firstSave = builder.BuildSaveOptions();
        FilePickerSaveOptions secondSave = builder.BuildSaveOptions();

        Assert.NotSame(first, second);
        Assert.NotSame(firstSave, secondSave);
    }

    [Fact]
    public void BuildFolderOptions_ShouldRespectAllowMultiple()
    {
        IFilePickerOptionsBuilder builder = FilePickerOptionsBuilder.Create();

        builder.AllowMultiple(true);

        Assert.True(builder.BuildFolderOptions().AllowMultiple);
    }
}

/// <summary>
/// 只为满足 IStorageFolder 参数类型而存在的空实现；测试只验证引用被原样保存。
/// </summary>
public class StubProxy : DispatchProxy
{
    protected override object Invoke(MethodInfo targetMethod, object[] args)
    {
        if (targetMethod.ReturnType == typeof(void))
        {
            return null;
        }

        return targetMethod.ReturnType.IsValueType
            ? Activator.CreateInstance(targetMethod.ReturnType)
            : null;
    }

    public static T Create<T>() where T : class
    {
        return DispatchProxy.Create<T, StubProxy>();
    }
}
