using System;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using FinalTick.App.Models;

namespace FinalTick.App.Services;

/// <summary>落盘在 exe 同目录 settings.json 的配置。</summary>
public sealed class AppSettings
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        // 让科目名等中文按原样落盘，方便手改配置。
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly string FilePath =
        Path.Combine(AppContext.BaseDirectory, "settings.json");

    /// <summary>全局单例，App 启动时由 <see cref="Load"/> 装配。</summary>
    public static AppSettings Current { get; private set; } = new();

    // --- 提示音：每种提示一个文件路径 + 音量（0–100） ---
    public string? WarningSoundPath { get; set; }
    public string? SegmentEndSoundPath { get; set; }
    public string? ContiguousSwitchSoundPath { get; set; }

    public double WarningVolume { get; set; } = 80;
    public double SegmentEndVolume { get; set; } = 100;
    public double ContiguousSwitchVolume { get; set; } = 100;

    // --- 行为 ---
    /// <summary>下考前多少分钟提醒。</summary>
    public int LeadMinutes { get; set; } = 15;

    /// <summary>看板上按钮无操作后隐藏的秒数。</summary>
    public double AutoHideSeconds { get; set; } = 4;

    public ThemePreference Theme { get; set; } = ThemePreference.System;

    // --- 上次的考试设置 ---
    public ExamMode LastMode { get; set; } = ExamMode.Single;
    public string LastSubject1 { get; set; } = Subjects.All[0];
    public string LastSubject2 { get; set; } = Subjects.All[1];

    /// <summary>形如 "16:35"。</summary>
    public string LastStart1 { get; set; } = "16:35";
    public string LastStart2 { get; set; } = "17:45";

    public int LastDuration1 { get; set; } = 140;
    public int LastDuration2 { get; set; } = 70;

    public string? GetSoundPath(CueKind kind) => kind switch
    {
        CueKind.Warning => WarningSoundPath,
        CueKind.SegmentEnd => SegmentEndSoundPath,
        CueKind.ContiguousSwitch => ContiguousSwitchSoundPath,
        _ => null
    };

    public void SetSoundPath(CueKind kind, string? path)
    {
        switch (kind)
        {
            case CueKind.Warning: WarningSoundPath = path; break;
            case CueKind.SegmentEnd: SegmentEndSoundPath = path; break;
            case CueKind.ContiguousSwitch: ContiguousSwitchSoundPath = path; break;
        }
    }

    /// <summary>0–1 的播放音量。</summary>
    public double GetVolume(CueKind kind) => kind switch
    {
        CueKind.Warning => WarningVolume / 100.0,
        CueKind.SegmentEnd => SegmentEndVolume / 100.0,
        CueKind.ContiguousSwitch => ContiguousSwitchVolume / 100.0,
        _ => 1.0
    };

    public void SetVolume(CueKind kind, double percent)
    {
        percent = Math.Clamp(percent, 0, 100);
        switch (kind)
        {
            case CueKind.Warning: WarningVolume = percent; break;
            case CueKind.SegmentEnd: SegmentEndVolume = percent; break;
            case CueKind.ContiguousSwitch: ContiguousSwitchVolume = percent; break;
        }
    }

    /// <summary>读配置。文件不存在或损坏时退回默认值，不抛异常。</summary>
    public static void Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var json = File.ReadAllText(FilePath);
                var loaded = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
                if (loaded is not null)
                {
                    Current = loaded;
                }
            }
        }
        catch (Exception)
        {
            Current = new AppSettings();
        }
    }

    /// <summary>写配置。失败时静默忽略（例如目录只读）。</summary>
    public static void Save()
    {
        try
        {
            File.WriteAllText(FilePath, JsonSerializer.Serialize(Current, JsonOptions));
        }
        catch (Exception)
        {
            // 存不下就算了，不影响正在进行的考试。
        }
    }
}
