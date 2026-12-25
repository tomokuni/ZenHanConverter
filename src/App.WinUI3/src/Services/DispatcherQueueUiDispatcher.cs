using EsUtil.ZenHanConverter.App.Core.Interfaces;
using Microsoft.UI.Dispatching;
using System;

namespace EsUtil.ZenHanConverter.App.WinUI3.Services;

/// <summary>Windows App SDK の DispatcherQueue を用いて UI スレッドへ処理を委譲します。</summary>
/// <remarks>DispatcherQueue への依存を本クラスだけに閉じ込めます（他クラスは <see cref="IUiDispatcher"/> を参照します）。</remarks>
/// <remarks>DispatcherQueueUiDispatcher の新しいインスタンスを初期化します。</remarks>
/// <param name="dispatcherQueue">委譲先のディスパッチキュー（null 不可）。</param>
public sealed class DispatcherQueueUiDispatcher(DispatcherQueue dispatcherQueue) : IUiDispatcher
{
    /// <summary>委譲先のディスパッチキュー。</summary>
    private readonly DispatcherQueue _dispatcherQueue = dispatcherQueue;

    /// <inheritdoc/>
    public void Post(Action action)
    {
        if (_dispatcherQueue.HasThreadAccess)
        {
            action();
            return;
        }

        // DispatcherQueue は優先度付きのオーバーロードしか公開していないため、通常優先度で委譲する
        _ = _dispatcherQueue.TryEnqueue(DispatcherQueuePriority.Normal, () => action());
    }
}
