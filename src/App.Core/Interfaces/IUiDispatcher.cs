using System;

namespace EsUtil.ZenHanConverter.App.Core.Interfaces;

/// <summary>UI スレッドへ処理を委譲する抽象化を提供します。</summary>
/// <remarks>
/// 共有の提示層（<c>App.Core.Presentation</c>）は UI フレームワークの型を参照できないため、
/// このインターフェースを通じて UI スレッドへ処理を依頼します。<br/>
/// 実装は各 UI（Avalonia UI / MewUI / WinUI 3 / WinForms）が持ちます。
/// </remarks>
public interface IUiDispatcher
{
    /// <summary>UI スレッドでアクションを実行します。</summary>
    /// <param name="action">実行するアクション（null 不可）。</param>
    /// <remarks>
    /// 呼び出し元が既に UI スレッドである場合はその場で実行します（イベントの順序を保つため）。<br/>
    /// 別スレッドである場合は UI スレッドのキューへ登録します。
    /// </remarks>
    void Post(Action action);
}
