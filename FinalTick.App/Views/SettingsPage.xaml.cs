using System;
using System.IO;
using FinalTick.App.Models;
using FinalTick.App.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace FinalTick.App.Views;

/// <summary>提示音、提醒时机与外观设置。</summary>
public sealed partial class SettingsPage : Page
{
    private readonly SoundService _sound = new();
    private bool _loading;

    public SettingsPage()
    {
        InitializeComponent();

        // 应用有显式主题时同步到设置页，避免深色模式下短暂显示浅色内容。
        RequestedTheme = MainWindow.Instance?.CurrentTheme ?? ElementTheme.Default;

        _loading = true;

        WarningFile.Initialize(CueKind.Warning, _sound);
        SegmentEndFile.Initialize(CueKind.SegmentEnd, _sound);
        SwitchFile.Initialize(CueKind.ContiguousSwitch, _sound);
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

        // Set the page first so its visual tree never renders one frame in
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

    private void OnBackClick(object sender, RoutedEventArgs e)
    {
        if (Frame?.CanGoBack == true)
        {
            Frame.GoBack();
        }
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        AppSettings.Save();
        _sound.Dispose();
        base.OnNavigatedFrom(e);
    }
}
