using EsUtil.ZenHanConverter.App.Core.Interfaces;
using System;
using System.Threading;

namespace EsUtil.ZenHanConverter.App.WinForms.Services;

/// <summary>WinForms の同期コンテキストを用いて UI スレッドへ処理を委譲します。</summary>
/// <remarks>
/// WinForms の型ではなく <see cref="SynchronizationContext"/> を使うため、UI スレッドの生成時に
/// インスタンス化すれば以降はフレームワークの型に依存しません。<br/>
/// UI スレッド以外（テスト等）で生成された場合は、その場で実行します。
/// </remarks>
public sealed class SynchronizationContextUiDispatcher : IUiDispatcher
{
    /// <summary>生成時の UI スレッドの同期コンテキスト（UI スレッド以外では null）。</summary>
    private readonly SynchronizationContext? _context = SynchronizationContext.Current;

    /// <inheritdoc/>
    public void Post(Action action)
    {
        if (_context is null || ReferenceEquals(_context, SynchronizationContext.Current))
        {
            action();
            return;
        }

        _context.Post(static state => ((Action)state!)(), action);
    }
}
