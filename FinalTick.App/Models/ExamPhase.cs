namespace FinalTick.App.Models;

/// <summary>看板所处的阶段。</summary>
public enum ExamPhase
{
    /// <summary>第一科开考之前。</summary>
    BeforeExam,

    /// <summary>某一科考试进行中。</summary>
    InSegment,

    /// <summary>双科之间的科间休息。</summary>
    Break,

    /// <summary>全部科目已结束。</summary>
    Finished
}
