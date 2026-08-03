using System;
using System.Collections.Generic;
using FinalTick.App.Models;

namespace FinalTick.App.Services;

/// <summary>把考试安排 + 当前时刻换算成看板状态，以及排定提示时间表。都是纯函数。</summary>
public static class ExamClock
{
    /// <summary>算出 <paramref name="now"/> 时刻的看板快照。</summary>
    public static ExamStatus Evaluate(ExamPlan plan, DateTime now)
    {
        var first = plan.First;

        if (now < first.Start)
        {
            return new ExamStatus(
                ExamPhase.BeforeExam,
                0,
                "考前准备",
                first.Subject,
                first.RangeText,
                first.Start - now,
                now,
                first.Start);
        }

        for (var i = 0; i < plan.Segments.Count; i++)
        {
            var seg = plan.Segments[i];

            if (now < seg.End)
            {
                // 落在本段内，或落在本段之前的空隙里（即科间休息）。
                if (now >= seg.Start)
                {
                    return new ExamStatus(
                        ExamPhase.InSegment,
                        i,
                        "考试进行中",
                        seg.Subject,
                        seg.RangeText,
                        seg.End - now,
                        seg.Start,
                        seg.End);
                }

                // i == 0 的空隙已由上面的 now < first.Start 提前返回吃掉。
                var prevEnd = i > 0 ? plan.Segments[i - 1].End : seg.Start;
                return new ExamStatus(
                    ExamPhase.Break,
                    i,
                    "科间休息",
                    seg.Subject,
                    seg.RangeText,
                    seg.Start - now,
                    prevEnd,
                    seg.Start);
            }
        }

        var last = plan.Last;
        return new ExamStatus(
            ExamPhase.Finished,
            plan.Segments.Count - 1,
            "考试结束",
            last.Subject,
            last.RangeText,
            TimeSpan.Zero,
            last.Start,
            last.End);
    }

    /// <summary>
    /// 排定全部提示。<paramref name="leadMinutes"/> 是下考前多少分钟提醒。
    /// 连考时第一科的下考提示会替换成一条转换提示。
    /// </summary>
    public static List<CueSchedule> BuildCues(ExamPlan plan, int leadMinutes)
    {
        var cues = new List<CueSchedule>();
        var lead = TimeSpan.FromMinutes(Math.Max(0, leadMinutes));
        var contiguous = plan.IsContiguous;

        for (var i = 0; i < plan.Segments.Count; i++)
        {
            var seg = plan.Segments[i];
            var isLast = i == plan.Segments.Count - 1;

            if (lead > TimeSpan.Zero && seg.Duration > lead)
            {
                cues.Add(new CueSchedule(
                    seg.End - lead,
                    CueKind.Warning,
                    $"距 {seg.Subject} 结束还有 {lead.TotalMinutes:0} 分钟"));
            }

            if (contiguous && !isLast)
            {
                var next = plan.Segments[i + 1];
                cues.Add(new CueSchedule(
                    seg.End,
                    CueKind.ContiguousSwitch,
                    $"{seg.Subject} 结束，{next.Subject} 开始，请立即翻页作答"));
            }
            else
            {
                cues.Add(new CueSchedule(
                    seg.End,
                    CueKind.SegmentEnd,
                    isLast ? "全部考试结束，请停止作答" : $"{seg.Subject} 考试结束"));
            }
        }

        cues.Sort((a, b) => a.At.CompareTo(b.At));
        return cues;
    }

    /// <summary>倒计时文字。阶段总长 ≥ 1 小时用 H:mm:ss，否则 mm:ss，位宽保持稳定。</summary>
    public static string FormatCountdown(TimeSpan remaining, TimeSpan phaseLength)
    {
        if (remaining < TimeSpan.Zero)
        {
            remaining = TimeSpan.Zero;
        }

        // 向上取整到秒，这样倒计时结束与提示触发在同一时刻归零。
        var total = (long)Math.Ceiling(remaining.TotalSeconds);
        var hours = total / 3600;
        var minutes = total % 3600 / 60;
        var seconds = total % 60;

        return phaseLength >= TimeSpan.FromHours(1)
            ? $"{hours}:{minutes:00}:{seconds:00}"
            : $"{minutes:00}:{seconds:00}";
    }
}
