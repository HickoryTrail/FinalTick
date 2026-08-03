using System;

namespace FinalTick.App.Models;

/// <summary>一个考试时段。</summary>
public sealed record ExamSegment(string Subject, DateTime Start, TimeSpan Duration)
{
    public DateTime End => Start + Duration;

    /// <summary>形如「16:35 – 18:55」。</summary>
    public string RangeText => $"{Start:HH:mm} – {End:HH:mm}";
}
