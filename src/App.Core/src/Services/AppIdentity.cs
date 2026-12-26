using System;
using System.IO;

namespace EsUtil.ZenHanConverter.App.Core.Services;

/// <summary>アプリの同一性（製品名・タスクバー識別子・アイコン）の唯一の定義です。</summary>
/// <remarks>4 つの UI 版が同じ値を使うため、ウィンドウアイコンとタスクバーのグループ分けがずれないようにします。</remarks>
public static class AppIdentity
{
    /// <summary>製品名（ウィンドウ タイトル・保存先フォルダーに使う）。</summary>
    public const string ProductName = "ZenHanConverter";

    /// <summary>タスクバーのグループ分けに使うアプリ ユーザー モデル ID。</summary>
    /// <remarks>逆ドメイン形式で、4 つの UI 版が共通の値をプロセスへ設定します。</remarks>
    public const string AppUserModelId = "EsUtil.ZenHanConverter";

    /// <summary>ウィンドウとタスクバーのアイコンに使う SVG ファイル名。</summary>
    /// <remarks>
    /// 4 つの UI 版が実行時に同じアイコンを使います。<br/>
    /// exe とタスクバーのピン止めが参照するネイティブアイコンは、
    /// <c>src/App.Core/src/Icons/ZenHanConverter.ico</c> に組み立てます。
    /// </remarks>
    public const string IconFileName = "ic_fluent_text_font_24_filled.svg";

    /// <summary>ネイティブ exe とタスクバーのピン止めに埋め込む ICO ファイル名。</summary>
    public const string NativeIconFileName = "ZenHanConverter.ico";

    /// <summary>設定とログを置くフォルダー（<c>%LOCALAPPDATA%\ZenHanConverter</c>）を取得します。</summary>
    public static string LocalAppDataFolder { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        ProductName);

    /// <summary>実行時に組み立てるアイコンファイルを置くフォルダー（<c>%TEMP%\ZenHanConverter</c>）を取得します。</summary>
    public static string TempFolder { get; } = Path.Combine(Path.GetTempPath(), ProductName);
}
