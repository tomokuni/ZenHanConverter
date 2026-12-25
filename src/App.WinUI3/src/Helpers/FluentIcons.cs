using System.Runtime.InteropServices.WindowsRuntime;
using EsUtil.Platform.Core.Svg;
using EsUtil.ZenHanConverter.App.Core.Icons;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;

namespace EsUtil.ZenHanConverter.App.WinUI3.Helpers;

/// <summary>アプリで使用する Fluent Icons のアイコン画像を提供する静的クラス。</summary>
/// <remarks>
/// <b>形状は XAML の型変換を通さず画素へ展開して作る</b>: WinUI 3 の <c>Geometry</c> を
/// <c>XamlBindingHelper.ConvertValue</c> で作る方法は起動経路で失敗することがある。
/// 解析は EsUtil の <see cref="SvgPathParser"/>、画素への展開は <see cref="SvgPathRasterizer"/> が単一所有する。
/// </remarks>
public static class FluentIcons
{
    /// <summary>ナビゲーションペインのアイコンサイズ（論理ピクセル）。</summary>
    private const int IconSize = 16;

    /// <summary>アイコンの描画色（Fluent の TextFillColorPrimary 相当）。</summary>
    private const uint IconArgb = 0xFF1B1B1B;

    /// <summary>Fluent Icons の「Convert Range」アイコンの画像を取得します。</summary>
    /// <value>16px で展開した Convert Range のアイコン画像。</value>
    public static ImageSource ConvertRange => Create(FluentIconData.ConvertRange);

    /// <summary>Fluent Icons の「Text Font」アイコンの画像を取得します。</summary>
    /// <value>16px で展開した Text Font のアイコン画像。</value>
    public static ImageSource TextFont => Create(FluentIconData.TextFont);

    /// <summary>Fluent Icons の「Settings」アイコンの画像を取得します。</summary>
    /// <value>16px で展開した Settings のアイコン画像。</value>
    public static ImageSource Settings => Create(FluentIconData.Settings);

    /// <summary>SVG のパスデータを画素へ展開し、WriteableBitmap へ書き込みます。</summary>
    /// <param name="pathData">SVG のパスデータ（d 属性の値）。</param>
    /// <returns>展開したアイコン画像。</returns>
    private static ImageSource Create(string pathData)
    {
        var figures = SvgPathParser.Parse(pathData);
        var pixels = SvgPathRasterizer.Rasterize(figures, IconSize, IconArgb);
        var image = new WriteableBitmap(IconSize, IconSize);
        using (var target = image.PixelBuffer.AsStream())
        {
            target.Write(pixels);
        }

        image.Invalidate();
        return image;
    }
}