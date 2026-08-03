namespace FinalTick.App.Models;

/// <summary>提示种类，每种可独立配置音频文件与音量。</summary>
public enum CueKind
{
    /// <summary>下考前若干分钟的提醒。</summary>
    Warning,

    /// <summary>下考时刻。</summary>
    SegmentEnd,

    /// <summary>两科连考时的转换提示。</summary>
    ContiguousSwitch
}
