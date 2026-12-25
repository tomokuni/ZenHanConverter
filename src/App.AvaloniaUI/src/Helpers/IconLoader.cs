using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using EsUtil.ZenHanConverter.App.Core.Icons;
using System;

namespace EsUtil.ZenHanConverter.App.AvaloniaUI.Helpers;

/// <summary>アプリのウィンドウアイコンを共有 SVG から生成します。</summary>
internal static class IconLoader
{
    /// <summary>指定された SVG ファイルからウィンドウアイコンを生成します。</summary>
    /// <param name="fileName">SVG ファイル名。</param>
    /// <param name="size">アイコンの一辺（ピクセル）。</param>
    /// <returns>生成したウィンドウアイコン。</returns>
    internal static WindowIcon LoadWindowIcon(string fileName, int size = 32)
    {
        var icon = FluentIconData.Source.Load(fileName);
        var geometry = icon.PathData.Count == 0
            ? StreamGeometry.Parse("M0,0")
            : StreamGeometry.Parse(string.Join(" ", icon.PathData));

        var pixels = Math.Max(1, size);
        var bitmap = new RenderTargetBitmap(new PixelSize(pixels, pixels), new Vector(96, 96));
        using (var context = bitmap.CreateDrawingContext())
        {
            var scale = pixels / 24.0;
            using (context.PushTransform(Matrix.CreateScale(scale, scale)))
            {
                context.DrawGeometry(Brushes.Black, null, geometry);
            }
        }

        return new WindowIcon(bitmap);
    }

    /// <summary>指定された SVG ファイルからタイトルバー用のジオメトリを生成します。</summary>
    /// <param name="fileName">SVG ファイル名。</param>
    /// <returns>タイトルバー用のジオメトリ。</returns>
    internal static Geometry LoadGeometry(string fileName)
    {
        var icon = FluentIconData.Source.Load(fileName);
        return icon.PathData.Count == 0
            ? StreamGeometry.Parse("M0,0")
            : StreamGeometry.Parse(string.Join(" ", icon.PathData));
    }
}
