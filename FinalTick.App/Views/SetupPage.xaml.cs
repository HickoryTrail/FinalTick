using System;
using System.Collections.Generic;
using FinalTick.App.Models;
using FinalTick.App.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace FinalTick.App.Views;

/// <summary>开考前的配置界面。</summary>
public sealed partial class SetupPage : Page
{
    private const int SingleDefaultDuration = 140;
    private const int DualDefaultDuration = 70;

    /// <summary>初始化期间抑制各输入控件的事件。</summary>
    private bool _loading;

    /// <summary>已经生效的模式，用来分辨真正的模式切换与事件补发。</summary>
    private ExamMode _appliedMode;

    public SetupPage()
    {
        InitializeComponent();
        LoadFromSettings();
    }

    private ExamMode SelectedMode =>
        ModeRadios.SelectedIndex == 1 ? ExamMode.Dual : ExamMode.Single;

    private void LoadFromSettings()
    {
        _loading = true;

        foreach (var subject in Subjects.All)
        {
            Subject1Combo.Items.Add(subject);
            Subject2Combo.Items.Add(subject);
        }

        var s = AppSettings.Current;
        Subject1Combo.SelectedIndex = Math.Max(0, Array.IndexOf(Subjects.All, s.LastSubject1));
        Subject2Combo.SelectedIndex = Math.Max(0, Array.IndexOf(Subjects.All, s.LastSubject2));
        Start1Picker.Time = ParseTime(s.LastStart1, new TimeSpan(16, 35, 0));
        Start2Picker.Time = ParseTime(s.LastStart2, new TimeSpan(17, 45, 0));
        Duration1Box.Value = s.LastDuration1;
        Duration2Box.Value = s.LastDuration2;
        ModeRadios.SelectedIndex = s.LastMode == ExamMode.Dual ? 1 : 0;

        _loading = false;

        ApplyModeVisuals();
        Refresh();
    }

    private static TimeSpan ParseTime(string? value, TimeSpan fallback) =>
        TimeSpan.TryParse(value, out var parsed) ? parsed : fallback;


    /// <summary>取科目名：选了预设就用预设，否则用手输的文本。</summary>
    private static string ReadSubject(ComboBox combo) =>
        combo.SelectedItem is string picked ? picked : (combo.Text ?? string.Empty).Trim();

    private void ApplyModeVisuals()
    {
        _appliedMode = SelectedMode;
        var dual = SelectedMode == ExamMode.Dual;
        Segment2Card.Visibility = dual ? Visibility.Visible : Visibility.Collapsed;
        Segment1Header.Text = dual ? "第一科" : "考试科目";
    }

    private void OnModeChanged(object sender, SelectionChangedEventArgs e)
    {
        // RadioButtons 的 SelectionChanged 会在构造之后异步补发一次，那时 _loading
        // 已经是 false，若不比对模式就会把刚读回来的时长冲成默认值。
        if (_loading || SelectedMode == _appliedMode)
        {
            ApplyModeVisuals();
            return;
        }

        // 切模式时把持续时间拉回该模式的默认值，避免留着上一个模式的时长。
        _loading = true;
        var dual = SelectedMode == ExamMode.Dual;
        Duration1Box.Value = dual ? DualDefaultDuration : SingleDefaultDuration;
        Duration2Box.Value = DualDefaultDuration;
        _loading = false;

        ApplyModeVisuals();
        Refresh();
    }

    private void OnPlanInputChanged(object sender, SelectionChangedEventArgs e) => Refresh();

    private void OnTimeChanged(object sender, TimePickerValueChangedEventArgs e) => Refresh();

    private void OnNumberChanged(NumberBox sender, NumberBoxValueChangedEventArgs args) => Refresh();

    /// <summary>按当前输入组装考试安排；输入不完整时返回 null。</summary>
    private ExamPlan? BuildPlan()
    {
        if (Subject1Combo.SelectedItem is not string subject1)
        {
            return null;
        }

        var today = DateTime.Today;
        var segments = new List<ExamSegment>
        {
            new(subject1, today + Start1Picker.Time, TimeSpan.FromMinutes(ReadDuration(Duration1Box)))
        };

        if (SelectedMode == ExamMode.Dual)
        {
            if (Subject2Combo.SelectedItem is not string subject2)
            {
                return null;
            }

            segments.Add(new ExamSegment(
                subject2,
                today + Start2Picker.Time,
                TimeSpan.FromMinutes(ReadDuration(Duration2Box))));
        }

        return new ExamPlan(SelectedMode, segments);
    }

    private static double ReadDuration(NumberBox box) =>
        double.IsNaN(box.Value) ? 0 : box.Value;

    /// <summary>刷新结束时间提示与校验状态。</summary>
    private void Refresh()
    {
        if (_loading)
        {
            return;
        }

        var plan = BuildPlan();
        if (plan is null)
        {
            StartButton.IsEnabled = false;
            return;
        }

        End1Text.Text = $"结束 {plan.Segments[0].End:HH:mm}";
        if (plan.Segments.Count > 1)
        {
            End2Text.Text = $"结束 {plan.Segments[1].End:HH:mm}";
        }

        var error = plan.Validate();
        if (error is not null)
        {
            ShowHint(InfoBarSeverity.Error, error);
            StartButton.IsEnabled = false;
            return;
        }

        StartButton.IsEnabled = true;

        if (DateTime.Now >= plan.Last.End)
        {
            ShowHint(InfoBarSeverity.Warning, "这场考试的时间已经过去，进入看板会直接显示「考试结束」。");
        }
        else if (plan.IsContiguous)
        {
            ShowHint(InfoBarSeverity.Informational, "两科首尾相连，将在交接时刻播放专门的转换提示。");
        }
        else
        {
            HintBar.IsOpen = false;
        }
    }

    private void ShowHint(InfoBarSeverity severity, string message)
    {
        HintBar.Severity = severity;
        HintBar.Message = message;
        HintBar.IsOpen = true;
    }

    private void OnStartClick(object sender, RoutedEventArgs e)
    {
        var plan = BuildPlan();
        if (plan is null || plan.Validate() is not null)
        {
            return;
        }

        SaveToSettings(plan);
        Frame.Navigate(typeof(ExamPage), plan);
    }

    private void SaveToSettings(ExamPlan plan)
    {
        var s = AppSettings.Current;
        s.LastMode = plan.Mode;
        s.LastSubject1 = plan.Segments[0].Subject;
        s.LastStart1 = Start1Picker.Time.ToString(@"hh\:mm");
        s.LastDuration1 = (int)ReadDuration(Duration1Box);

        if (plan.Segments.Count > 1)
        {
            s.LastSubject2 = plan.Segments[1].Subject;
        }

        // 第二科的时间即便当前是单科模式也一并记住，切回双科时不用重填。
        s.LastStart2 = Start2Picker.Time.ToString(@"hh\:mm");
        s.LastDuration2 = (int)ReadDuration(Duration2Box);

        AppSettings.Save();
    }

    private async void OnSettingsClick(object sender, RoutedEventArgs e)
    {
        var dialog = new SettingsDialog { XamlRoot = XamlRoot };
        await dialog.ShowAsync();
        Refresh();
    }

    private void OnThemeClick(object sender, RoutedEventArgs e) =>
        MainWindow.Instance?.ToggleTheme();
}
