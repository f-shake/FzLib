using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using FzLib.Avalonia.Converters;
using FzLib.IO;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace FzLib.Avalonia.Controls;

public partial class FilePickerTextBox : UserControl
{
    public static readonly StyledProperty<bool> AllowMultipleProperty =
        AvaloniaProperty.Register<FilePickerTextBox, bool>(nameof(AllowMultiple));

    public static readonly StyledProperty<object> ButtonContentProperty =
            AvaloniaProperty.Register<FilePickerTextBox, object>(nameof(ButtonContent), "浏览..");

    public static readonly StyledProperty<string> FileNamesProperty =
        AvaloniaProperty.Register<FilePickerTextBox, string>(nameof(FileNames), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<string> LabelProperty =
                AvaloniaProperty.Register<FilePickerTextBox, string>(nameof(Label));
    public static readonly DirectProperty<FilePickerTextBox, string> SaveFileDefaultExtensionProperty =
        AvaloniaProperty.RegisterDirect<FilePickerTextBox, string>(nameof(SaveFileDefaultExtension),
            o => o.SaveFileDefaultExtension,
            (o, v) => o.SaveFileDefaultExtension = v);

    public static readonly DirectProperty<FilePickerTextBox, string> SaveFileSuggestedFileNameProperty =
        AvaloniaProperty.RegisterDirect<FilePickerTextBox, string>(nameof(SaveFileSuggestedFileName),
            o => o.SaveFileSuggestedFileName,
            (o, v) => o.SaveFileSuggestedFileName = v);

    public static readonly DirectProperty<FilePickerTextBox, string> SuggestedStartLocationProperty =
        AvaloniaProperty.RegisterDirect<FilePickerTextBox, string>(nameof(SuggestedStartLocation),
            o => o.SuggestedStartLocation,
            (o, v) => o.SuggestedStartLocation = v);

    public static readonly StyledProperty<string> TitleProperty =
        AvaloniaProperty.Register<FilePickerTextBox, string>(nameof(Title));
    private string saveFileDefaultExtension = default;

    private string saveFileSuggestedFileName = default;

    private string suggestedStartLocation = default;

    public FilePickerTextBox()
    {
        InitializeComponent();
        AddHandler(DragDrop.DragEnterEvent, DragEnter);
        AddHandler(DragDrop.DropEvent, Drop);
    }

    public enum PickerType
    {
        OpenFile,
        OpenFolder,
        SaveFile
    }

    public bool AllowMultiple
    {
        get => GetValue(AllowMultipleProperty);
        set => SetValue(AllowMultipleProperty, value);
    }

    public object ButtonContent
    {
        get => GetValue(ButtonContentProperty);
        set => SetValue(ButtonContentProperty, value);
    }

    public string FileNames
    {
        get => GetValue(FileNamesProperty);
        set => SetValue(FileNamesProperty, value);
    }

    public List<FilePickerFileType> FileTypeFilter { get; set; }

    public string Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public string SaveFileDefaultExtension
    {
        get => saveFileDefaultExtension;
        set => SetAndRaise(SaveFileDefaultExtensionProperty, ref saveFileDefaultExtension, value);
    }


    public string SaveFileSuggestedFileName
    {
        get => saveFileSuggestedFileName;
        set => SetAndRaise(SaveFileSuggestedFileNameProperty, ref saveFileSuggestedFileName, value);
    }

    public bool? ShowOverwritePrompt { get; set; }

    public string StringFileTypeFilter
    {
        set => FileTypeFilter = FilePickerFilterConverter.String2FilterList(value);
    }

    public string SuggestedStartLocation
    {
        get => suggestedStartLocation;
        set => SetAndRaise(SuggestedStartLocationProperty, ref suggestedStartLocation, value);
    }

    public string Title
    {
        get => this.GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public PickerType Type { get; set; } = PickerType.OpenFile;

    public void DragEnter(object sender, DragEventArgs e)
    {
        if (CanDrop(e))
        {
            e.DragEffects = DragDropEffects.Link;
        }
    }

    public void Drop(object sender, DragEventArgs e)
    {
        if (!CanDrop(e))
        {
            return;
        }
        var files = e.DataTransfer.TryGetFiles()?
            .Select(p => p?.TryGetLocalPath())
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .ToList();
        if (files is null or { Count: 0 })
        {
            return;
        }

        FileNames = AllowMultiple ? string.Join(Environment.NewLine, files) : files.First();
    }

    private async void Button_Click(object sender, RoutedEventArgs e)
    {
        var storageProvider = TopLevel.GetTopLevel(this).StorageProvider;
        string suggestedStartLocation = SuggestedStartLocation;
        if (suggestedStartLocation == null && !string.IsNullOrWhiteSpace(FileNames))
        {
            var file = FileNames.Split(Environment.NewLine)[0];
            if (Type is PickerType.OpenFile or PickerType.SaveFile && File.Exists(file))
            {
                suggestedStartLocation = Path.GetDirectoryName(file);
            }
            else if (Type is PickerType.OpenFolder && Directory.Exists(file))
            {
                suggestedStartLocation = file;
            }
        }

        IStorageFolder suggestedStartLocationUri = null;
        try
        {
            suggestedStartLocationUri = suggestedStartLocation == null
                ? null
                : await storageProvider.TryGetFolderFromPathAsync(suggestedStartLocation);
        }
        catch
        {
        }

        switch (Type)
        {
            case PickerType.OpenFile:
                var openFiles = await storageProvider.OpenFilePickerAsync(new FilePickerOpenOptions()
                {
                    AllowMultiple = AllowMultiple,
                    FileTypeFilter = FileTypeFilter,
                    Title = Title,
                    SuggestedStartLocation = suggestedStartLocationUri
                });
                if (openFiles.Count > 0)
                {
                    FileNames = string.Join(Environment.NewLine, openFiles.Select(p => GetPath(p)));
                    var a = openFiles[0].TryGetLocalPath();
                }

                break;
            case PickerType.OpenFolder:
                var folders = await storageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions()
                {
                    Title = Title,
                    AllowMultiple = AllowMultiple,
                    SuggestedStartLocation = suggestedStartLocationUri
                });
                if (folders != null && folders.Count > 0)
                {
                    FileNames = string.Join(Environment.NewLine, folders.Select(p => GetPath(p)));
                }

                break;
            case PickerType.SaveFile:
                var saveFiles = await storageProvider.SaveFilePickerAsync(new FilePickerSaveOptions()
                {
                    Title = Title,
                    FileTypeChoices = FileTypeFilter,
                    DefaultExtension = SaveFileDefaultExtension,
                    ShowOverwritePrompt = ShowOverwritePrompt,
                    SuggestedFileName = SaveFileSuggestedFileName,
                    SuggestedStartLocation = suggestedStartLocationUri
                });
                if (saveFiles != null)
                {
                    FileNames = GetPath(saveFiles);
                }

                break;
        }
    }

    private bool CanDrop(DragEventArgs e)
    {
        var files = e.DataTransfer.TryGetFiles();
        if (files is null || files.Length == 0)
        {
            return false;
        }

        var fileAttributes = new List<FileAttributes>();
        foreach (var file in files)
        {
            string path = file?.TryGetLocalPath();
            if (string.IsNullOrWhiteSpace(path))
            {
                return false;
            }
            try
            {
                fileAttributes.Add(File.GetAttributes(path));
            }
            catch
            {
                return false;
            }
        }

        if (Type == PickerType.SaveFile && fileAttributes.Count > 1)
        {
            return false;
        }

        var isAllDir = fileAttributes.All(p => p.HasFlag(FileAttributes.Directory));
        var isAllFile = fileAttributes.All(p => !p.HasFlag(FileAttributes.Directory));
        switch (Type)
        {
            case PickerType.OpenFile:
            case PickerType.SaveFile:
                if (AllowMultiple && isAllFile)
                {
                    return true;
                }
                else if (!AllowMultiple && fileAttributes.Count == 1 && isAllFile)
                {
                    return true;
                }

                break;
            case PickerType.OpenFolder:
                if (AllowMultiple && isAllDir)
                {
                    return true;
                }
                else if (!AllowMultiple && fileAttributes.Count == 1 && isAllDir)
                {
                    return true;
                }

                break;
        }

        return false;
    }

    public static string AndroidExternalFilesDir { get; set; }

    private string GetPath(IStorageItem file)
    {
        if (OperatingSystem.IsAndroid())
        {
            if (AndroidExternalFilesDir == null)
            {
                throw new ArgumentException(
                    "在Android中使用时，应当设置AndroidExternalFilesDir。" +
                    "值可以从Android项目中使用GetExternalFilesDir(string.Empty)" +
                    ".AbsolutePath.Split([\"Android\"], StringSplitOptions.None)[0]赋值");
            }
            var path = file.Path.LocalPath;
            return Path.Combine(AndroidExternalFilesDir, path.Split(':')[^1]);
        }

        return file.TryGetLocalPath();
    }
}
