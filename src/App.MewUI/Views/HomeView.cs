using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using EsUtil.ZenHanConverter.App.Core.Presentation.ViewModels;
using EsUtil.ZenHanConverter.App.Core.Presentation.Helpers;
using System;

namespace EsUtil.ZenHanConverter.App.MewUI.Views;

/// <summary>ホーム画面を表示するビューです。</summary>
/// <remarks>
/// 提供機能: <br/>
/// - 変換前/変換後のテキスト表示<br/>
/// - 変換前テキストの変更に対する自動変換<br/>
/// - 上下 2 分割と、分割バーのドラッグによる比率変更<br/><br/>
/// 特徴: <br/>
/// - コードファースト（C# Markup）で構築<br/>
/// - ObservableObject とのバインディング<br/>
/// - プリセット選択・クリップボード変換スイッチはタイトルバー（MainWindow）が所有<br/>
/// - 変換前テキストボックスは常に編集可能。変更時に ViewModel の BeforeText へ伝わり変換されます<br/>
/// - 上下の分割は MewUI の <see cref="SplitPanel"/> に委譲します。長さをスターサイズで保持するため、
///   ウィンドウの高さが変わっても上下の比率が維持されます
/// </remarks>
/// <remarks>HomeView の新しいインスタンスを初期化します。</remarks>
/// <param name="viewModel">ホーム画面の ViewModel。</param>
public sealed class HomeView(HomeViewModel viewModel) : UserControl
{
    /// <summary>分割バーの太さ（論理ピクセル）。</summary>
    private const double SplitterThickness = 6;

    /// <summary>画面の余白（論理ピクセル）。</summary>
    private const double ContentMargin = 24;

    /// <summary>ペインの最小高さ（論理ピクセル）。</summary>
    private const double MinPaneHeight = 40;

    /// <summary>テキスト領域の内側の余白（論理ピクセル）。</summary>
    private const double TextAreaPadding = 8;

    /// <summary>ホーム画面の ViewModel。</summary>
    private readonly HomeViewModel _viewModel = viewModel;

    /// <summary>分割バーをドラッグ中かどうか。</summary>
    private bool _isDraggingSplitter;

    /// <summary>ドラッグ開始時のマウス Y 座標（ウィンドウ座標・DIP）。</summary>
    private double _splitterDragStartY;

    /// <summary>分割比率を適用する SplitPanel。</summary>
    private SplitPanel? _splitPanel;

    /// <summary>ビューの内容を構築します。</summary>
    /// <returns>ホーム画面のルート要素。</returns>
    protected override Element? OnBuild()
    {
        var beforeText = new ObservableValue<string>(_viewModel.BeforeText);
        var convertedText = new ObservableValue<string>(_viewModel.ConvertedText);

        // ViewModel の変更を ObservableValue に反映
        _viewModel.PropertyChanged += (_, e) =>
        {
            if (string.Equals(e.PropertyName, nameof(HomeViewModel.BeforeText), System.StringComparison.Ordinal))
            {
                beforeText.Value = _viewModel.BeforeText;
            }
            else if (string.Equals(e.PropertyName, nameof(HomeViewModel.ConvertedText), System.StringComparison.Ordinal))
            {
                convertedText.Value = _viewModel.ConvertedText;
            }
            else if (string.Equals(e.PropertyName, nameof(HomeViewModel.SplitRatio), System.StringComparison.Ordinal)
                && _splitPanel is not null)
            {
                ApplySplitRatio(_splitPanel);
            }
        };

        var splitPanel = new SplitPanel()
            .Vertical()
            .SplitterThickness(SplitterThickness)
            .FirstLength(GridLength.Stars(SplitLayout.TopWeight(_viewModel.SplitRatio) * 100))
            .SecondLength(GridLength.Stars(SplitLayout.BottomWeight(_viewModel.SplitRatio) * 100))
            .MinFirst(MinPaneHeight)
            .MinSecond(MinPaneHeight)
            .Margin(ContentMargin)
            .First(BuildBeforePane(beforeText))
            .Second(BuildAfterPane(convertedText));

        _splitPanel = splitPanel;
        splitPanel.MouseDown += e => OnSplitterMouseDown(splitPanel, e);
        splitPanel.MouseMove += e => OnSplitterMouseMove(splitPanel, e);
        splitPanel.MouseUp += e => OnSplitterMouseUp(e);
        return splitPanel;
    }

    /// <summary>分割バーでマウスが押されたときにドラッグを開始します。</summary>
    /// <param name="splitPanel">分割バーを含むパネル。</param>
    /// <param name="e">マウスイベントデータ。</param>
    private void OnSplitterMouseDown(SplitPanel splitPanel, MouseEventArgs e)
    {
        if (e.Handled || !e.LeftButton) return;

        var localY = e.GetPosition(splitPanel).Y;
        var trackHeight = splitPanel.ActualHeight - SplitterThickness;
        var splitterY = SplitLayout.TopWeight(_viewModel.SplitRatio) * trackHeight;
        if (Math.Abs(localY - splitterY) > SplitterThickness * 2)
        {
            return;
        }

        _isDraggingSplitter = true;
        _splitterDragStartY = e.GetPosition(splitPanel).Y;
        _viewModel.BeginSplitRatioDrag();
        e.Handled = true;

        Global.MainWindow?.CaptureMouse(splitPanel, () => _isDraggingSplitter = false);
    }

    /// <summary>分割バーのドラッグ中に分割比率を更新します。</summary>
    /// <param name="splitPanel">分割バーを含むパネル。</param>
    /// <param name="e">マウスイベントデータ。</param>
    private void OnSplitterMouseMove(SplitPanel splitPanel, MouseEventArgs e)
    {
        if (!_isDraggingSplitter || e.Handled) return;

        var trackHeight = splitPanel.ActualHeight - SplitterThickness;
        var deltaY = e.GetPosition(splitPanel).Y - _splitterDragStartY;
        _viewModel.UpdateSplitRatioFromDragStart(deltaY, trackHeight);
        ApplySplitRatio(splitPanel);
        e.Handled = true;
    }

    /// <summary>分割バーのドラッグを終了します。</summary>
    /// <param name="e">マウスイベントデータ。</param>
    private void OnSplitterMouseUp(MouseEventArgs e)
    {
        if (!_isDraggingSplitter) return;

        _isDraggingSplitter = false;
        e.Handled = true;
        Global.MainWindow?.ReleaseMouseCapture();
    }

    /// <summary>ViewModel の分割比率を SplitPanel の上下ペインへ写します。</summary>
    /// <param name="splitPanel">分割比率を適用するパネル。</param>
    private void ApplySplitRatio(SplitPanel splitPanel)
    {
        splitPanel.FirstLength = GridLength.Stars(SplitLayout.TopWeight(_viewModel.SplitRatio) * 100);
        splitPanel.SecondLength = GridLength.Stars(SplitLayout.BottomWeight(_viewModel.SplitRatio) * 100);
    }

    /// <summary>変換前のペイン（見出し + 編集可能なテキスト）を構築します。</summary>
    /// <param name="beforeText">変換前テキストのバインド元。</param>
    /// <returns>変換前のペイン。</returns>
    /// <remarks>変換前テキストは編集可能。変更されると ViewModel 経由で自動変換されます。</remarks>
    private UIElement BuildBeforePane(ObservableValue<string> beforeText)
        => BuildPane(
            "変更前：",
            new MultiLineTextBox()
                .BindText(beforeText)
                .OnTextChanged(value => _viewModel.BeforeText = value));

    /// <summary>変換後のペイン（見出し + 読み取り専用のテキスト）を構築します。</summary>
    /// <param name="convertedText">変換後テキストのバインド元。</param>
    /// <returns>変換後のペイン。</returns>
    private static UIElement BuildAfterPane(ObservableValue<string> convertedText)
        => BuildPane(
            "変更後：",
            new MultiLineTextBox()
                .BindText(convertedText)
                .IsReadOnly(true));

    /// <summary>見出しとテキスト領域を縦に並べたペインを構築します。</summary>
    /// <param name="caption">見出しの文言。</param>
    /// <param name="textBox">表示するテキストボックス。</param>
    /// <returns>構築したペイン。</returns>
    /// <remarks>テキスト領域は残りの高さをすべて使用します（行の重みをスターサイズで指定）。</remarks>
    private static UIElement BuildPane(string caption, UIElement textBox)
        => new Grid()
            .Rows("Auto,*")
            .Children(
                new Label()
                    .Text(caption)
                    .Bold()
                    .Margin(0, 0, 0, 4)
                    .Row(0),
                new Border()
                    .Padding(TextAreaPadding)
                    .Row(1)
                    .Child(textBox));
}
