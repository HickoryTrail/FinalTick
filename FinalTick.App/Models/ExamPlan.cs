using System;
using System.Collections.Generic;

namespace FinalTick.App.Models;

/// <summary>一整场考试的安排。</summary>
public sealed class ExamPlan
{
    /// <summary>两科首尾相差在此范围内即视为连考。</summary>
    public static readonly TimeSpan ContiguousTolerance = TimeSpan.FromMinutes(1);

    public ExamPlan(ExamMode mode, IReadOnlyList<ExamSegment> segments)
    {
        Mode = mode;
        Segments = segments;
    }

    public ExamMode Mode { get; }

    public IReadOnlyList<ExamSegment> Segments { get; }

    public ExamSegment First => Segments[0];

    public ExamSegment Last => Segments[^1];

    /// <summary>双科且第二科紧接第一科结束，中间没有科间休息。</summary>
    public bool IsContiguous =>
        Segments.Count == 2 &&
        (Segments[1].Start - Segments[0].End).Duration() <= ContiguousTolerance;

    /// <summary>返回第一条校验错误，全部通过则返回 null。</summary>
    public string? Validate()
    {
        for (var i = 0; i < Segments.Count; i++)
        {
            if (Segments[i].Duration <= TimeSpan.Zero)
            {
                return $"第{i + 1}科的持续时间需大于 0 分钟。";
            }
        }

        if (Segments.Count == 2 && Segments[1].Start < Segments[0].End)
        {
            return "第二科的开始时间不能早于第一科的结束时间。";
        }

        return null;
    }
}
