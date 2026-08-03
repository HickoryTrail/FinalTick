using System;

namespace FinalTick.App.Models;

/// <summary>一条排定好的提示：到点播音效并显示文案。</summary>
public sealed record CueSchedule(DateTime At, CueKind Kind, string Message);
