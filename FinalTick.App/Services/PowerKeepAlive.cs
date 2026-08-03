using System;
using System.Runtime.InteropServices;

namespace FinalTick.App.Services;

/// <summary>
/// 考试期间阻止息屏与休眠。非打包应用里 SetThreadExecutionState 比 WinRT
/// DisplayRequest 更省事，释放时恢复默认电源行为。
/// </summary>
public sealed class PowerKeepAlive : IDisposable
{
    private const uint EsContinuous = 0x80000000;
    private const uint EsDisplayRequired = 0x00000002;
    private const uint EsSystemRequired = 0x00000001;

    private bool _disposed;

    private PowerKeepAlive()
    {
    }

    /// <summary>开始阻止息屏。失败时返回的实例释放也是安全的。</summary>
    public static PowerKeepAlive Acquire()
    {
        SetThreadExecutionState(EsContinuous | EsDisplayRequired | EsSystemRequired);
        return new PowerKeepAlive();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        SetThreadExecutionState(EsContinuous);
    }

    // 用 DllImport 而非 LibraryImport：后者要求项目开启 AllowUnsafeBlocks，
    // 为一个 uint 参数的调用不值得。
    [DllImport("kernel32.dll")]
    private static extern uint SetThreadExecutionState(uint esFlags);
}
