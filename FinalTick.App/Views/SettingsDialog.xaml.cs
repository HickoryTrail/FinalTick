using System;
using System.IO;
using FinalTick.App.Models;
using FinalTick.App.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace FinalTick.App.Views;

/// <summary>提示音、提醒时机与外观设置。</summary>
public sealed partial class SettingsDialog : ContentDialog
{
    private readonly SoundService _sound = new();
    private bool _loading;

    public SettingsDialog()
    {
        InitializeComponent();

        // ContentDialog 默认跟随系统主题；应用有显式主题时需要同步设置，
        // 否则在深色模式打开设置的一瞬间会出现浅色闪烁。
        RequestedTheme = MainWindow.Instance?.CurrentTheme ?? ElementTheme.Default;

        _loading = true;

        WarningFile.Initialize(CueKind.Warning, "提示音文件", _sound);
        SegmentEndFile.Initialize(CueKind.SegmentEnd, "提示音文件", _sound);
        SwitchFile.Initialize(CueKind.ContiguousSwitch, "提示音文件", _sound);
        WarningVolume.Initialize(CueKind.Warning);
        SegmentEndVolume.Initialize(CueKind.SegmentEnd);
        SwitchVolume.Initialize(CueKind.ContiguousSwitch);

        var s = AppSettings.Current;
        LeadBox.Value = s.LeadMinutes;
        AutoHideBox.Value = s.AutoHideSeconds;
        ThemeCombo.SelectedIndex = s.Theme switch
        {
            ThemePreference.Light => 1,
            ThemePreference.Dark => 2,
            _ => 0
        };

        PathText.Text = $"配置文件：{Path.Combine(AppContext.BaseDirectory, "settings.json")}";

        _loading = false;
    }

    private void OnLeadChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
    {
        if (_loading || double.IsNaN(args.NewValue))
        {
            return;
        }

        AppSettings.Current.LeadMinutes = (int)args.NewValue;
    }

    private void OnAutoHideChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
    {
        if (_loading || double.IsNaN(args.NewValue))
        {
            return;
        }

        AppSettings.Current.AutoHideSeconds = args.NewValue;
    }

    private void OnThemeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading)
        {
            return;
        }

        var preference = ThemeCombo.SelectedIndex switch
        {
            1 => ThemePreference.Light,
            2 => ThemePreference.Dark,
            _ => ThemePreference.System
        };

        // Set the dialog first so its visual tree never renders one frame in
        // the old theme while the host window is switching.
        RequestedTheme = preference switch
        {
            ThemePreference.Light => ElementTheme.Light,
            ThemePreference.Dark => ElementTheme.Dark,
            _ => ElementTheme.Default
        };
        AppSettings.Current.Theme = preference;
        MainWindow.Instance?.ApplyTheme(preference);
    }

    private void OnClosed(ContentDialog sender, ContentDialogClosedEventArgs args)
    {
        AppSettings.Save();
        _sound.Dispose();
    }
}
