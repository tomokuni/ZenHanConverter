using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;

namespace EsUtil.ZenHanConverter.App.AvaloniaUI.ViewModels;

/// <summary>ナビゲーションペインの項目を表します。</summary>
public sealed partial class NavigationItem(string tag, string label, Geometry icon) : ObservableObject
{
    /// <summary>ページタグを取得します。</summary>
    public string Tag { get; } = tag;

    /// <summary>表示ラベルを取得します。</summary>
    public string Label { get; } = label;

    /// <summary>項目アイコンの形状を取得します。</summary>
    public Geometry Icon { get; } = icon;

    /// <summary>現在選択されているかを取得または設定します。</summary>
    [ObservableProperty]
    public partial bool IsSelected { get; set; }
}
