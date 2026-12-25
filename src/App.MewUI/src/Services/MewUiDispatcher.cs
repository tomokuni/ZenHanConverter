using Aprillz.MewUI;
using EsUtil.ZenHanConverter.App.Core.Interfaces;
using System;

namespace EsUtil.ZenHanConverter.App.MewUI.Services;

/// <summary>MewUI のディスパッチャーを用いて UI スレッドへ処理を委譲します。</summary>
/// <remarks>MewUI の型への依存を本クラスだけに閉じ込めます（他クラスは <see cref="IUiDispatcher"/> を参照します）。</remarks>
public sealed class MewUiDispatcher : IUiDispatcher
{
    /// <inheritdoc/>
    public void Post(Action action)
    {
        var dispatcher = Application.Current?.Dispatcher;

        // アプリ初期化前と UI スレッド上では、その場で実行する（イベントの順序を保つ）
        if (dispatcher is null || dispatcher.IsOnUIThread)
        {
            action();
            return;
        }

        dispatcher.BeginInvoke(action);
    }
}
