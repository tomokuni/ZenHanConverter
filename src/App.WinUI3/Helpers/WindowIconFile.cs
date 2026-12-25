using EsUtil.Platform.Core;
using EsUtil.Platform.Core.Svg;
using EsUtil.ZenHanConverter.App.Core.Icons;
using EsUtil.ZenHanConverter.App.Core.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace EsUtil.ZenHanConverter.App.WinUI3.Helpers;

/// <summary>WinUI 3 のウィンドウアイコン用 ICO ファイルを組み立てます。</summary>
internal static class WindowIconFile
{
    private static readonly int[] s_sizes = [16, 20, 24, 32, 40, 48, 64, 256];
    private const uint IconArgb = 0xFF000000;
    private static string? s_path;

    /// <summary>ウィンドウアイコンの ICO ファイルを用意します。</summary>
    /// <returns>ICO ファイルの絶対パス。失敗時は空文字。</returns>
    internal static string Ensure()
    {
        if (s_path is not null)
        {
            return s_path;
        }

        try
        {
            Directory.CreateDirectory(AppIdentity.TempFolder);
            var path = Path.Combine(AppIdentity.TempFolder, "app-icon.ico");
            File.WriteAllBytes(path, Task.Run(Build).GetAwaiter().GetResult());
            s_path = path;
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // ICO の組み立てに失敗しても起動を妨げない。アイコンが既定のままになるだけである。
            s_path = string.Empty;
        }

        return s_path;
    }

    private static byte[] Build()
    {
        var icon = FluentIconData.Source.Load(AppIdentity.IconFileName);
        if (icon.PathData.Count == 0)
        {
            return [];
        }

        var figures = new List<SvgPathFigure>();
        foreach (var pathData in icon.PathData)
        {
            figures.AddRange(SvgPathParser.Parse(pathData));
        }

        return SvgIconFile.CreateIco(figures, s_sizes, IconArgb);
    }
}
