using System;
using System.Collections.Generic;
using FinalTick.App.Models;
using FinalTick.App.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;

namespace FinalTick.App.Views;

/// <summary>考试主看板。</summary>
public sealed partial class ExamPage : Page
{
    private static readonly TimeSpan BannerDuration = TimeSpan.FromSeconds(15);

    // The tick is re-aligned to the next whole second after every update. This
    // keeps the displayed countdown cadence even while cues remain time-based.
    private readonly DispatcherTimer _tick = new() { Interval = TimeSpan.FromMilliseconds(100) };
    private readonly DispatcherTimer _bannerTimer = new() { Interval = BannerDuration };
    private readonly DispatcherTimer _idleTimer = new();
    private readonly SoundService _sound = new();

    private ExamPlan? _plan;
    private CueScheduler? _scheduler;
    private PowerKeepAlive? _keepAlive;
    private bool _toolsVisible = true;
    private bool _stopping;
    private string? _lastCountdownText;

    public ExamPage()
    {
        InitializeComponent();

        _tick.Tick += OnTick;
        _bannerTimer.Tick += OnBannerTimeout;
        _idleTimer.Tick += OnIdleTimeout;

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);

        if (e.Parameter is not ExamPlan plan)
        {
            return;
        }

        _plan = plan;
        _scheduler = new CueScheduler(
            ExamClock.BuildCues(plan, AppSettings.Current.LeadMinutes),
            DateTime.Now);
        _lastCountdownText = null;

        SetUpOverview(plan);
        UpdateDisplay(DateTime.Now);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        MainWindow.Instance?.SetFullScreen(true);
        SyncFullScreenIcon();

        _keepAlive = PowerKeepAlive.Acquire();

        _idleTimer.Interval = TimeSpan.FromSeconds(Math.Max(1, AppSettings.Current.AutoHideSeconds));
        _idleTimer.Start();
        _tick.Start();

        Focus(FocusState.Programmatic);
    }

    private void OnUnloaded(object sender, RoutedEventArgs e) => Teardown();

    private void Teardown()
    {
        _tick.Stop();
        _bannerTimer.Stop();
        _idleTimer.Stop();

        _keepAlive?.Dispose();
        _keepAlive = null;

        _sound.Dispose();
    }

    private void OnTick(object? sender, object e)
    {
        var now = DateTime.Now;
        UpdateDisplay(now);

        var untilNextSecond = Math.Max(50, 1000 - now.Millisecond);
        _tick.Interval = TimeSpan.FromMilliseconds(untilNextSecond);

        if (_scheduler is null)
        {
            return;
        }

        foreach (var cue in _scheduler.Advance(now))
        {
            _sound.Play(cue.Kind);
            ShowBanner(cue.Message);
        }
    }

    private void UpdateDisplay(DateTime now)
    {
        ClockText.Text = now.ToString("HH:mm:ss");

        if (_plan is null)
        {
            return;
        }

        var status = ExamClock.Evaluate(_plan, now);

        SubjectText.Text = status.Phase switch
        {
            ExamPhase.BeforeExam => $"即将开始：{status.SubjectText}",
            ExamPhase.Break => $"下一科：{status.SubjectText}",
            _ => status.SubjectText
        };

        RangeText.Text = status.RangeText;
        StatusText.Text = status.StatusText;
        CountdownText.Foreground = PickCountdownBrush(status);

        if (status.Phase == ExamPhase.Finished)
        {
            SetCountdownText("00:00");
            PhaseProgress.Visibility = Visibility.Collapsed;
        }
        else
        {
            SetCountdownText(ExamClock.FormatCountdown(
                status.Remaining,
                status.PhaseEnd - status.PhaseStart));
            PhaseProgress.Visibility = Visibility.Visible;
            PhaseProgress.Value = status.Progress;
        }

        UpdateOverviewHighlight(status);
    }

    /// <summary>倒计时配色随紧迫度递进，取主题资源而不写死颜色。</summary>
    private Brush PickCountdownBrush(ExamStatus status)
    {
        return status.Phase switch
        {
            ExamPhase.Finished => CountdownSecondaryBrushSample.Foreground,
            _ when status.Remaining <= TimeSpan.FromMinutes(1) => CountdownCriticalBrushSample.Foreground,
            ExamPhase.InSegment when status.Remaining <= TimeSpan.FromMinutes(15)
                => CountdownCautionBrushSample.Foreground,
            _ => CountdownNormalBrushSample.Foreground
        };
    }

    private void SetCountdownText(string text)
    {
        if (string.Equals(_lastCountdownText, text, StringComparison.Ordinal))
        {
            return;
        }

        CountdownText.Text = text;
        _lastCountdownText = text;
    }

    private void SetUpOverview(ExamPlan plan)
    {
        if (plan.Segments.Count < 2)
        {
            OverviewPanel.Visibility = Visibility.Collapsed;
            return;
        }

        OverviewPanel.Visibility = Visibility.Visible;
        OverviewLine1.Text = FormatOverviewLine(1, plan.Segments[0]);
        OverviewLine2.Text = FormatOverviewLine(2, plan.Segments[1]);
    }

    private string FormatOverviewLine(int index, ExamSegment segment) =>
        $"{index}. {segment.Subject}  {segment.RangeText}";

    /// <summary>用不透明度标出当前正在进行的那一科。</summary>
    private void UpdateOverviewHighlight(ExamStatus status)
    {
        if (OverviewPanel.Visibility != Visibility.Visible)
        {
            return;
        }

        var active = status.Phase == ExamPhase.InSegment ? status.SegmentIndex : -1;
        OverviewLine1.Opacity = active == 0 ? 1.0 : 0.45;
        OverviewLine2.Opacity = active == 1 ? 1.0 : 0.45;
    }

    private void ShowBanner(string message)
    {
        CueText.Text = message;
        Fade(CueBanner, 1, TimeSpan.FromMilliseconds(220));

        _bannerTimer.Stop();
        _bannerTimer.Start();
    }

    private void OnBannerTimeout(object? sender, object e)
    {
        _bannerTimer.Stop();
        Fade(CueBanner, 0, TimeSpan.FromMilliseconds(400));
    }

    private static void Fade(UIElement target, double to, TimeSpan duration)
    {
        var animation = new DoubleAnimation
        {
            To = to,
            Duration = duration,
            EnableDependentAnimation = true
        };

        Storyboard.SetTarget(animation, target);
        Storyboard.SetTargetProperty(animation, "Opacity");

        var storyboard = new Storyboard();
        storyboard.Children.Add(animation);
        storyboard.Begin();
    }

    // --- 按钮自动隐藏 ---

    private void OnUserActivity(object sender, PointerRoutedEventArgs e) => WakeTools();

    private void OnKeyActivity(object sender, KeyRoutedEventArgs e) => WakeTools();

    private void WakeTools()
    {
        if (!_toolsVisible)
        {
            _toolsVisible = true;
            ToolPanel.IsHitTestVisible = true;
            Fade(ToolPanel, 1, TimeSpan.FromMilliseconds(150));
        }

        _idleTimer.Stop();
        _idleTimer.Interval = TimeSpan.FromSeconds(Math.Max(1, AppSettings.Current.AutoHideSeconds));
        _idleTimer.Start();
    }

    private void OnIdleTimeout(object? sender, object e)
    {
        _idleTimer.Stop();

        if (!_toolsVisible)
        {
            return;
        }

        _toolsVisible = false;
        ToolPanel.IsHitTestVisible = false;
        Fade(ToolPanel, 0, TimeSpan.FromMilliseconds(400));
    }

    // --- 按钮 ---

    private void OnFullScreenClick(object sender, RoutedEventArgs e)
    {
        var window = MainWindow.Instance;
        if (window is null)
        {
            return;
        }

        window.SetFullScreen(!window.IsFullScreen);
        SyncFullScreenIcon();
        WakeTools();
    }

    /// <summary>Segoe Fluent Icons 的 BackToWindow / FullScreen 码位。</summary>
    private const int BackToWindowCodepoint = 0xE73F;
    private const int FullScreenCodepoint = 0xE740;

    private void SyncFullScreenIcon()
    {
        // 全屏时显示「退出全屏」图标，反之显示「进入全屏」。
        var isFull = MainWindow.Instance?.IsFullScreen == true;
        FullScreenIcon.Glyph = char.ConvertFromUtf32(
            isFull ? BackToWindowCodepoint : FullScreenCodepoint);
    }

    private async void OnStopClick(object sender, RoutedEventArgs e)
    {
        if (_stopping)
        {
            return;
        }

        _stopping = true;
        WakeTools();

        try
        {
            var dialog = new ContentDialog
            {
                XamlRoot = XamlRoot,
                Title = "终止考试",
                Content = "确定要结束当前考试并返回设置界面吗？",
                PrimaryButtonText = "终止考试",
                CloseButtonText = "继续考试",
                DefaultButton = ContentDialogButton.Close
            };

            if (await dialog.ShowAsync() == ContentDialogResult.Primary)
            {
                Teardown();
                MainWindow.Instance?.SetFullScreen(false);
                Frame.Navigate(typeof(SetupPage));
            }
        }
        finally
        {
            _stopping = false;
        }
    }

    private async void OnSettingsClick(object sender, RoutedEventArgs e)
    {
        WakeTools();

        var dialog = new SettingsDialog { XamlRoot = XamlRoot };
        await dialog.ShowAsync();

        // 提前提醒的分钟数可能变了，按新设置重排剩余提示。
        if (_plan is not null)
        {
            _scheduler = new CueScheduler(
                ExamClock.BuildCues(_plan, AppSettings.Current.LeadMinutes),
                DateTime.Now);
            UpdateDisplay(DateTime.Now);
        }

        _idleTimer.Interval = TimeSpan.FromSeconds(Math.Max(1, AppSettings.Current.AutoHideSeconds));
        WakeTools();
    }

    private void OnThemeClick(object sender, RoutedEventArgs e)
    {
        MainWindow.Instance?.ToggleTheme();
        UpdateDisplay(DateTime.Now);
        WakeTools();
    }
}
