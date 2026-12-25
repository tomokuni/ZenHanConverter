using System;
using System.IO;
using EsUtil.ZenHanConverter.App.Core.Services;

namespace EsUtil.ZenHanConverter.App.Core.Models;

/// <summary>アプリが使うフォルダーの場所を単一所有します。</summary>
/// <remarks>保存先のルートは <c>%LOCALAPPDATA%\ZenHanConverter</c> です。<br/>
/// 旧名（<c>ClipboardZenHanConverter</c>）のフォルダーは、<see cref="Migrate()"/> が初回だけ内容を写します。</remarks>
public static class AppPaths
{
    /// <summary>現在の製品名（保存先フォルダー名にも使う）。</summary>
    public const string ProductName = AppIdentity.ProductName;

    /// <summary>旧製品名（移行元のフォルダー名）。</summary>
    private const string OldProductName = "ClipboardZenHanConverter";

    /// <summary>設定とプリセットを置くルート フォルダーを取得します。</summary>
    /// <value><c>%LOCALAPPDATA%\ZenHanConverter</c></value>
    public static string RootFolder { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        ProductName);

    /// <summary>旧名のルート フォルダーを取得します（移行元）。</summary>
    public static string OldRootFolder { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        OldProductName);

    /// <summary>ルート フォルダー配下のファイルのパスを組み立てます。</summary>
    /// <param name="fileName">ファイル名（サブ フォルダーを含めない）。</param>
    /// <returns>組み立てた絶対パス。</returns>
    public static string GetFilePath(string fileName) => Path.Combine(RootFolder, fileName);

    /// <summary>旧名のフォルダーから現在のフォルダーへ不足分を移行します。</summary>
    /// <returns>移行したファイル数。移行が不要だった場合（旧フォルダーが無い／移行先に同じファイルが既にある）と、列挙やコピーで移行できなかったファイルだけの場合は 0。</returns>
    /// <remarks>現在のフォルダーに不足しているファイルだけを旧フォルダーから写します（上書きしません）。<br/>
    /// 旧フォルダーは残します（移行後に利用者が判断して削除できるようにするため）。<br/>
    /// **移行は起動を止めない best-effort** とします（読めないファイルがあっても、アプリは既定値で起動できます）。
    /// 次回起動で不足ファイルだけを再試行できるため、一部だけのコピー失敗でも移行を永久に抑止しません。</remarks>
    public static int Migrate() => Migrate(RootFolder, OldRootFolder);

    /// <summary>指定したルート フォルダー間で設定とプリセットを移行します（テスト可能な内部入口）。</summary>
    /// <param name="rootFolder">移行先のルート フォルダー。</param>
    /// <param name="oldRootFolder">移行元のルート フォルダー。</param>
    /// <returns>移行したファイル数。移行不要または失敗時は 0。</returns>
    internal static int Migrate(string rootFolder, string oldRootFolder)
    {
        try
        {
            if (!Directory.Exists(oldRootFolder))
            {
                return 0;
            }

            var migrated = 0;
            foreach (var source in Directory.GetFiles(oldRootFolder, "*", SearchOption.AllDirectories))
            {
                try
                {
                    var relative = Path.GetRelativePath(oldRootFolder, source);
                    var destination = Path.Combine(rootFolder, relative);
                    if (File.Exists(destination))
                    {
                        continue;
                    }

                    var directory = Path.GetDirectoryName(destination);
                    if (!string.IsNullOrEmpty(directory))
                    {
                        Directory.CreateDirectory(directory);
                    }

                    File.Copy(source, destination, overwrite: false);
                    migrated++;
                }
                catch (IOException)
                {
                    // 使用中・権限などで写せないファイルだけを残し、次回起動で再試行する
                }
                catch (UnauthorizedAccessException)
                {
                    // 同上
                }
                catch (NotSupportedException)
                {
                    // 同上
                }
            }

            return migrated;
        }
        catch (IOException)
        {
            // 列挙が失敗した場合は、起動を止めずに既定値へ進む
            return 0;
        }
        catch (UnauthorizedAccessException)
        {
            // 同上
            return 0;
        }
        catch (NotSupportedException)
        {
            // 同上
            return 0;
        }
    }
}
