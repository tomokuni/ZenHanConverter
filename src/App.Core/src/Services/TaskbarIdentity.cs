using EsUtil.Platform.Core;
using EsUtil.Platform.Core.Native.Win;
using System;

namespace EsUtil.ZenHanConverter.App.Core.Services;

/// <summary>タスクバーでのグループ分けに使うアプリ ユーザー モデル ID をプロセスへ設定します。</summary>
/// <remarks>ウィンドウを作る前に 1 回だけ適用します。設定に失敗してもアプリの起動は継続します。</remarks>
public static class TaskbarIdentity
{
    /// <summary>このアプリのアプリ ユーザー モデル ID をプロセスへ設定します。</summary>
    public static void Apply() => Apply(AppIdentity.AppUserModelId);

    /// <summary>指定されたアプリ ユーザー モデル ID をプロセスへ設定します。</summary>
    /// <param name="appUserModelId">アプリ ユーザー モデル ID。</param>
    /// <returns>設定できた場合は true。</returns>
    public static bool Apply(string appUserModelId)
    {
        try
        {
            return WinAppUserModelId.TrySetProcessAppUserModelId(appUserModelId);
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // AUMID の設定に失敗しても機能は損なわれない。タスクバーのグループ分けが既定のままになるだけである。
            return false;
        }
    }
}
