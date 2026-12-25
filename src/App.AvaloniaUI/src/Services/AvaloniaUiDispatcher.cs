using Avalonia.Threading;
using EsUtil.ZenHanConverter.App.Core.Interfaces;
using System;

namespace EsUtil.ZenHanConverter.App.AvaloniaUI.Services;

/// <summary>Avalonia UI のディスパッチャーを用いて UI スレッドへ処理を委譲します。</summary>
/// <remarks>Avalonia の型への依存を本クラスだけに閉じ込めます（他クラスは <see cref="IUiDispatcher"/> を参照します）。</remarks>
public sealed class AvaloniaUiDispatcher : IUiDispatcher
{
    /// <inheritdoc/>
    public void Post(Action action)
    {
        if (Dispatcher.UIThread.CheckAccess())
        {
            action();
            return;
        }

        Dispatcher.UIThread.Post(action);
    }
}
