using System;
using FinalTick.App.Services;
using FinalTick.App.Views;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;

namespace FinalTick.App;

/// <summary>承载 SetupPage / ExamPage 的单一窗口，兼管全屏与深浅色。</summary>
public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        if (AppWindowTitleBar.IsCustomizationSupported())
        {
            AppWindow.TitleBar.ButtonBackgroundColor = Colors.Transparent;
            AppWindow.TitleBar.ButtonInactiveBackgroundColor = Colors.Transparent;
        }

        Instance = this;
        AppWindow.Resize(new Windows.Graphics.SizeInt32(1100, 760));
        ApplyTheme(AppSettings.Current.Theme);
        RootFrame.Navigate(typeof(SetupPage));
    }

    /// <summary>当前窗口，供文件选择器取窗口句柄用。</summary>
    public static MainWindow? Instance { get; private set; }

    /// <summary>当前窗口解析后的主题，供弹出内容保持与窗口一致。</summary>
    public ElementTheme CurrentTheme => RootGrid.ActualTheme;

    public bool IsFullScreen =>
        AppWindow.Presenter.Kind == AppWindowPresenterKind.FullScreen;

    public IntPtr WindowHandle => WinRT.Interop.WindowNative.GetWindowHandle(this);

    public void SetFullScreen(bool fullScreen)
    {
        var wanted = fullScreen
            ? AppWindowPresenterKind.FullScreen
            : AppWindowPresenterKind.Overlapped;

        if (AppWindow.Presenter.Kind != wanted)
        {
            AppWindow.SetPresenter(wanted);
        }

        AppTitleBar.Visibility = fullScreen ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <summary>套用深浅色偏好，Mica 背景会自动跟随。</summary>
    public void ApplyTheme(ThemePreference preference)
    {
        RootGrid.RequestedTheme = preference switch
        {
            ThemePreference.Light => ElementTheme.Light,
            ThemePreference.Dark => ElementTheme.Dark,
            _ => ElementTheme.Default
        };
    }

    /// <summary>在浅色与深色间切换。当前跟随系统时，先取实际外观再翻到相反的一侧。</summary>
    public void ToggleTheme()
    {
        var isDark = RootGrid.ActualTheme == ElementTheme.Dark;
        var next = isDark ? ThemePreference.Light : ThemePreference.Dark;

        AppSettings.Current.Theme = next;
        AppSettings.Save();
        ApplyTheme(next);
    }
}
