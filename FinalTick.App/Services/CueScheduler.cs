using System;
using System.Collections.Generic;
using FinalTick.App.Models;

namespace FinalTick.App.Services;

/// <summary>
/// 按时间推进提示队列。构造时已经过去的提示会被静默吃掉，
/// 这样中途启动或重进看板都不会补播一串历史提示。
/// </summary>
public sealed class CueScheduler
{
    private readonly List<CueSchedule> _cues;
    private int _next;

    public CueScheduler(IEnumerable<CueSchedule> cues, DateTime now)
    {
        _cues = [.. cues];
        _cues.Sort((a, b) => a.At.CompareTo(b.At));

        while (_next < _cues.Count && _cues[_next].At <= now)
        {
            _next++;
        }
    }

    /// <summary>取出到 <paramref name="now"/> 为止应当触发的提示，按时间顺序。</summary>
    public IReadOnlyList<CueSchedule> Advance(DateTime now)
    {
        List<CueSchedule>? due = null;

        while (_next < _cues.Count && _cues[_next].At <= now)
        {
            due ??= [];
            due.Add(_cues[_next]);
            _next++;
        }

        return due ?? (IReadOnlyList<CueSchedule>)Array.Empty<CueSchedule>();
    }
}
