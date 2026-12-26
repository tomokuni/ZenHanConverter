using System;
using EsUtil.Platform.Core.Svg;

namespace EsUtil.ZenHanConverter.App.Core.Icons;

/// <summary>Fluent Icons の SVG アセットからパスデータを提供する静的クラス。</summary>
/// <remarks>
/// <b>SVG の読み込みと解析は EsUtil の <see cref="SvgIconSource"/> が単一所有する</b>
/// （埋め込みリソースの検索・SVG の XML 解釈・パスデータの取り出し・キャッシュ）。
/// 本クラスは本アプリの埋め込みリソースの前置きとアイコン名だけを与える。
/// </remarks>
public static class FluentIconData
{
    /// <summary>Convert Range アイコンの SVG ファイル名。</summary>
    private const string ConvertRangeFile = "ic_fluent_convert_range_24_regular.svg";

    /// <summary>Settings アイコンの SVG ファイル名。</summary>
    private const string SettingsFile = "ic_fluent_settings_24_regular.svg";

    /// <summary>ナビゲーション メニュー アイコンの SVG ファイル名。</summary>
    private const string NavigationMenuFile = "ic_fluent_navigation_24_regular.svg";

    /// <summary>アプリのウィンドウアイコンの SVG ファイル名。</summary>
    private const string TextFontFile = "ic_fluent_text_font_24_filled.svg";

    /// <summary>埋め込みリソースの前置き（<c>App.Core</c> の論理名と一致させる）。</summary>
    private const string ResourcePrefix = "EsUtil.ZenHanConverter.App.Core.Icons.";

    /// <summary>アイコンの読み込み元。</summary>
    private static readonly SvgIconSource s_source =
        SvgIconSource.FromEmbeddedResource(typeof(FluentIconData).Assembly, ResourcePrefix);

    /// <summary>埋め込みアイコンの読み込み元を取得します。</summary>
    /// <value>このアセンブリの Fluent アイコン SVG を読み込む <see cref="SvgIconSource"/>。</value>
    public static SvgIconSource Source => s_source;

    /// <summary>Fluent Icons の「Convert Range」アイコンの SVG パスデータを取得します。</summary>
    /// <value>24px グリッドで描かれた Convert Range の SVG パスデータ（d 属性の値）。</value>
    public static string ConvertRange => Load(ConvertRangeFile);

    /// <summary>Fluent Icons の「Settings」アイコンの SVG パスデータを取得します。</summary>
    /// <value>24px グリッドで描かれた Settings の SVG パスデータ（d 属性の値）。</value>
    public static string Settings => Load(SettingsFile);

    /// <summary>Fluent Icons の「Navigation」アイコンの SVG パスデータを取得します。</summary>
    /// <value>24px グリッドで描かれたナビゲーション メニューの SVG パスデータ（d 属性の値）。</value>
    public static string NavigationMenu => Load(NavigationMenuFile);

    /// <summary>Fluent Icons の「Text Font」アイコンの SVG パスデータを取得します。</summary>
    /// <value>24px グリッドで描かれた Text Font の SVG パスデータ（d 属性の値）。</value>
    public static string TextFont => LoadAll(TextFontFile);

    /// <summary>指定された SVG ファイルからパスデータを読み込みます。</summary>
    /// <param name="fileName">Icons フォルダ内の SVG ファイル名。</param>
    /// <returns>抽出したパスデータ。</returns>
    /// <exception cref="InvalidOperationException">埋め込みリソースまたはパスデータが見つからない場合。</exception>
    private static string Load(string fileName)
    {
        var icon = s_source.Load(fileName);
        return icon.PathData.Count > 0
            ? icon.PathData[0]
            : throw new InvalidOperationException($"アイコンのパスデータを取得できません: {fileName}");
    }

    /// <summary>指定された SVG ファイルのすべてのパスデータを読み込みます。</summary>
    /// <param name="fileName">Icons フォルダー内の SVG ファイル名。</param>
    /// <returns>アイコンを構成するすべてのパスデータを結合した文字列。</returns>
    private static string LoadAll(string fileName)
    {
        var icon = s_source.Load(fileName);
        return icon.PathData.Count > 0
            ? string.Join(" ", icon.PathData)
            : throw new InvalidOperationException($"アイコンのパスデータを取得できません: {fileName}");
    }
}