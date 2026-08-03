using System;

namespace FinalTick.App.Models;

/// <summary>某一时刻的看板快照。</summary>
public sealed record ExamStatus(
    ExamPhase Phase,
    int SegmentIndex,
    string StatusText,
    string SubjectText,
    string RangeText,
    TimeSpan Remaining,
    DateTime PhaseStart,
    DateTime PhaseEnd)
{
    /// <summary>当前阶段已完成的比例，0–1。阶段无长度时返回 0。</summary>
    public double Progress
    {
        get
        {
            var total = (PhaseEnd - PhaseStart).TotalSeconds;
            if (total <= 0)
            {
                return Phase == ExamPhase.Finished ? 1 : 0;
            }

            var done = total - Remaining.TotalSeconds;
            return Math.Clamp(done / total, 0, 1);
        }
    }
}
