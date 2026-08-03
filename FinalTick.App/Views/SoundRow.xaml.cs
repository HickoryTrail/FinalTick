using System;
using System.IO;
using FinalTick.App.Models;
using FinalTick.App.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Storage.Pickers;

namespace FinalTick.App.Views;

/// <summary>设置页里配置一种提示音文件的设置项。</summary>
public sealed partial class SoundRow : UserControl
{
    private static readonly string[] AudioExtensions =
        [".wav", ".mp3", ".m4a", ".wma", ".flac", ".ogg"];

    private CueKind _kind;
    private SoundService? _sound;
    public SoundRow()
    {
        InitializeComponent();
    }

    /// <summary>由设置页调用，绑定到某一种提示并载入当前值。</summary>
    public void Initialize(CueKind kind, string title, SoundService sound)
    {
        _kind = kind;
        _sound = sound;
        TitleText.Text = title;

        UpdateDisplay();
    }

    private void UpdateDisplay()
    {
        var path = AppSettings.Current.GetSoundPath(_kind);
        var hasPath = !string.IsNullOrWhiteSpace(path);
        var fileExists = hasPath && File.Exists(path);

        if (!hasPath)
        {
            FileText.Text = "未设置（此提示将静音）";
        }
        else if (!fileExists)
        {
            FileText.Text = $"文件已丢失：{Path.GetFileName(path)}";
        }
        else
        {
            FileText.Text = Path.GetFileName(path);
        }

        // A stale path can still be cleared, but preview only works when the
        // file is actually available.
        PreviewButton.IsEnabled = fileExists;
        ClearButton.IsEnabled = hasPath;
    }

    private async void OnPickClick(object sender, RoutedEventArgs e)
    {
        var window = MainWindow.Instance;
        if (window is null)
        {
            return;
        }

        var picker = new FileOpenPicker { SuggestedStartLocation = PickerLocationId.MusicLibrary };
        foreach (var ext in AudioExtensions)
        {
            picker.FileTypeFilter.Add(ext);
        }

        // 非打包应用必须先把 picker 关联到窗口句柄。
        WinRT.Interop.InitializeWithWindow.Initialize(picker, window.WindowHandle);

        try
        {
            var file = await picker.PickSingleFileAsync();
            if (file is not null)
            {
                AppSettings.Current.SetSoundPath(_kind, file.Path);
                AppSettings.Save();
                UpdateDisplay();
            }
        }
        catch (Exception)
        {
            // 选择器被取消或失败，保持原值。
        }
    }

    private void OnPreviewClick(object sender, RoutedEventArgs e) => _sound?.Play(_kind);

    private void OnClearClick(object sender, RoutedEventArgs e)
    {
        AppSettings.Current.SetSoundPath(_kind, null);
        AppSettings.Save();
        UpdateDisplay();
    }

}
