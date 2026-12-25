using CommunityToolkit.Mvvm.ComponentModel;
using EsUtil.Platform.Core.Native;
using EsUtil.ZenHanConverter.App.Core.Interfaces;
using EsUtil.ZenHanConverter.App.Core.Logging;
using EsUtil.ZenHanConverter.App.Core.Models;
using EsUtil.ZenHanConverter.App.Core.Presentation.Helpers;
using Microsoft.Extensions.Logging;
using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace EsUtil.ZenHanConverter.App.Core.Presentation.ViewModels;

/// <summary>ホーム画面のデータを管理し、クリップボード監視と文字変換を実行します。</summary>
/// <remarks>
/// 提供機能: <br/>
/// - クリップボードの内容変更監視と自動文字変換<br/>
/// - 変換結果のクリップボードへの書き戻し<br/>
/// - 変換中の再帰的イベント防止（<c>_isUpdatingClipboard</c> フラグ + <see cref="SemaphoreSlim"/>）<br/><br/>
/// 特徴: <br/>
/// - 4 つの UI で共有する唯一の実装です（UI ごとの複製を持ちません）<br/>
/// - <see cref="IClipboardService"/> / <see cref="ITextConverter"/> / <see cref="IUiDispatcher"/> に依存します（DIP）<br/>
/// - 排他制御によりクリップボード変更イベントの重複処理を防ぎます<br/>
/// - クリップボード変換が無効（<see cref="AppSetting.IsClipboardConvertEnabled"/> が false）の場合は読み書きを一切行いません<br/>
/// - 全角/半角変換は常に有効です（切り替えできるのはクリップボード連携だけです）<br/><br/>
/// 処理フロー: <br/>
/// 1. クリップボード変更イベントを受信し、UI スレッドへ委譲<br/>
/// 2. 排他制御（<see cref="SemaphoreSlim.WaitAsync(int)"/>）<br/>
/// 3. 変換前テキストを更新<br/>
/// 4. <see cref="ITextConverter.Convert"/> で変換<br/>
/// 5. 変換結果が元のテキストと異なる場合だけクリップボードへ書き戻し
/// </remarks>
public partial class HomeViewModel : ObservableObject, IDisposable
{
    /// <summary>ロガー（バックグラウンドの変換は画面に出ないため、記録で追えるようにする）。</summary>
    private static readonly ILogger s_logger = AppLog.CreateLogger(nameof(HomeViewModel));

    /// <summary>テキスト変換器（DIP: ITextConverter）。</summary>
    private readonly ITextConverter _converter;

    /// <summary>クリップボードサービス（DIP: IClipboardService）。</summary>
    private readonly IClipboardService _clipboardService;

    /// <summary>クリップボード変更監視（DIP: IClipboardChangeMonitor）。</summary>
    private readonly IClipboardChangeMonitor _clipboardMonitor;

    /// <summary>アプリ設定。クリップボード変換の有効/無効を参照します。</summary>
    private readonly AppSetting _appSetting;

    /// <summary>UI スレッドへの委譲先。</summary>
    private readonly IUiDispatcher _uiDispatcher;

    /// <summary>クリップボード変更イベントの排他制御用セマフォ。</summary>
    private readonly SemaphoreSlim _clipboardSemaphore = new(1, 1);

    /// <summary>クリップボード書き戻し中フラグ（再帰防止）。</summary>
    private bool _isUpdatingClipboard;

    /// <summary>Dispose 済みフラグ。</summary>
    private bool _disposed;

    /// <summary>ドラッグ開始時の分割比率。</summary>
    private double _splitRatioDragStart = SplitLayout.DefaultRatio;

    /// <summary>現在の分割比率（上ペインが占める割合）。</summary>
    [ObservableProperty]
    public partial double SplitRatio { get; set; } = SplitLayout.DefaultRatio;

    /// <summary>分割比率を上下限へ補正して設定します。</summary>
    /// <param name="ratio">設定する分割比率。</param>
    public void SetSplitRatio(double ratio) => SplitRatio = SplitLayout.ClampRatio(ratio);

    /// <summary>分割比率のプロパティ変更時に上下限へ補正します。</summary>
    /// <param name="value">変更後の分割比率。</param>
    partial void OnSplitRatioChanged(double value)
    {
        var clamped = SplitLayout.ClampRatio(value);
        if (!double.Equals(SplitRatio, clamped))
        {
            SplitRatio = clamped;
        }
    }

    /// <summary>分割バーのドラッグ開始時に現在の比率を保持します。</summary>
    public void BeginSplitRatioDrag() => _splitRatioDragStart = SplitRatio;

    /// <summary>ドラッグ開始点からの移動量で分割比率を更新します。</summary>
    /// <param name="deltaY">ドラッグ開始点からの垂直移動量（下方が正）。</param>
    /// <param name="trackHeight">上下ペインの合計高さ。</param>
    public void UpdateSplitRatioFromDragStart(double deltaY, double trackHeight)
        => SetSplitRatio(SplitLayout.RatioFromDrag(_splitRatioDragStart, deltaY, trackHeight));

    /// <summary>前回通知からの移動量で分割比率を更新します。</summary>
    /// <param name="deltaY">前回通知からの垂直移動量（下方が正）。</param>
    /// <param name="trackHeight">上下ペインの合計高さ。</param>
    public void UpdateSplitRatioFromDelta(double deltaY, double trackHeight)
        => SetSplitRatio(SplitLayout.RatioFromDrag(SplitRatio, deltaY, trackHeight));

    /// <summary>変換前のテキストを取得または設定します。</summary>
    /// <remarks>クリップボードからの取り込み、または変換前テキストの編集で更新されます。<br/>
    /// 変更時は自動的に変換され、<see cref="ConvertedText"/> へ反映されます。</remarks>
    [ObservableProperty]
    public partial string BeforeText { get; set; } = "";

    /// <summary>変換後のテキストを取得または設定します。</summary>
    [ObservableProperty]
    public partial string ConvertedText { get; set; } = "";

    /// <summary>HomeViewModel の新しいインスタンスを初期化します。</summary>
    /// <param name="converter">テキスト変換器。</param>
    /// <param name="clipboardService">クリップボードサービス。</param>
    /// <param name="clipboardMonitor">クリップボード変更監視。</param>
    /// <param name="appSetting">アプリ設定。クリップボード変換の有効/無効を参照します。</param>
    /// <param name="uiDispatcher">UI スレッドへの委譲先。</param>
    public HomeViewModel(
        ITextConverter converter,
        IClipboardService clipboardService,
        IClipboardChangeMonitor clipboardMonitor,
        AppSetting appSetting,
        IUiDispatcher uiDispatcher)
    {
        _converter = converter;
        _clipboardService = clipboardService;
        _clipboardMonitor = clipboardMonitor;
        _appSetting = appSetting;
        _uiDispatcher = uiDispatcher;
        _clipboardMonitor.Changed += Clipboard_ContentChanged;
    }

    /// <summary>クリップボードのイベント購読を解除します。</summary>
    public void Dispose()
    {
        if (_disposed) return;
        _clipboardMonitor.Changed -= Clipboard_ContentChanged;
        _clipboardSemaphore.Dispose();
        _disposed = true;
        GC.SuppressFinalize(this);
    }

    /// <summary>変換前テキストの変更時に呼び出され、変換後テキストを更新します。</summary>
    /// <param name="value">新しい変換前テキスト。</param>
    /// <remarks>クリップボード書き戻し中は再入を避けるため何もしません。<br/>
    /// 変更の要因（クリップボード取り込み・テキストボックスの編集）に関わらず変換を実行します。</remarks>
    partial void OnBeforeTextChanged(string value)
    {
        if (_isUpdatingClipboard) return;
        ConvertedText = ConvertForDisplay(value);
    }

    /// <summary>変換前テキストを表示用の変換後テキストへ変換します。</summary>
    /// <param name="text">変換前テキスト。</param>
    /// <returns>変換後テキスト。変化がない場合は「変換不要」の文言。</returns>
    private string ConvertForDisplay(string text)
    {
        if (string.IsNullOrEmpty(text))
            return "";

        var converted = _converter.Convert(text);
        return string.Equals(text, converted, StringComparison.Ordinal) ? HomeDisplayText.NoChange : converted;
    }

    /// <summary>クリップボードの内容変更時に呼び出されます。</summary>
    /// <param name="sender">イベントソース。</param>
    /// <param name="e">イベントデータ。</param>
    /// <remarks>バインド済みプロパティを更新するため、処理は UI スレッドへ委譲します。</remarks>
    private void Clipboard_ContentChanged(object? sender, EventArgs e)
        => _uiDispatcher.Post(() => _ = RunClipboardChangeAsync());

    /// <summary>クリップボード変更の処理を実行し、想定内の失敗を握ります。</summary>
    /// <returns>処理の完了を表すタスク。</returns>
    private async Task RunClipboardChangeAsync()
    {
        if (_disposed) return;

        try
        {
            await HandleClipboardChangeAsync();
        }
        catch (UnauthorizedAccessException ex)
        {
            // バックグラウンド時のアクセス拒否は想定内だが、握りつぶさず記録する（「変換されない」を追えるようにする）
            s_logger.LogClipboardAccessFailed(ex, "読み取りまたは書き戻し");
        }
        catch (COMException ex)
        {
            s_logger.LogClipboardAccessFailed(ex, "読み取りまたは書き戻し");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // 想定外の失敗は変換を中止する（イベント ハンドラーから起動しているため、未観測にしない）
            s_logger.LogClipboardConversionFailed(ex, "クリップボード変更の処理");
        }
    }

    /// <summary>クリップボード変更を非同期に処理します。</summary>
    /// <remarks>
    /// <see cref="SemaphoreSlim"/> で排他制御を行い、複数のイベントが同時に処理されるのを防ぎます。<br/>
    /// 注意点: クリップボード変換が無効な場合、読み取りも書き戻しも行いません。
    /// </remarks>
    private async Task HandleClipboardChangeAsync()
    {
        if (_disposed) return;

        if (!await _clipboardSemaphore.WaitAsync(0))
            return;

        try
        {
            if (_disposed || _isUpdatingClipboard || !_appSetting.IsClipboardConvertEnabled)
            {
                s_logger.LogClipboardConversionSkipped("変換が無効、または書き戻し中");
                return;
            }

            var text = _clipboardService.TryReadText(out var readText) ? readText : null;
            if (string.IsNullOrEmpty(text))
            {
                s_logger.LogClipboardConversionSkipped("テキストが空");
                return;
            }

            // 内容は記録しない（機密が含まれ得るため、文字数だけで切り分ける）
            s_logger.LogClipboardChanged(text.Length);

            if (string.Equals(ConvertedText, text, StringComparison.Ordinal))
            {
                s_logger.LogClipboardConversionSkipped("表示中の変換結果と同じ");
                return;
            }

            // await 中に無効化された場合は、読み取り結果を破棄してクリップボードに触れない。
            if (!_appSetting.IsClipboardConvertEnabled)
            {
                s_logger.LogClipboardConversionSkipped("読み取り中に変換が無効化された");
                return;
            }

            BeforeText = text;
            if (string.Equals(ConvertedText, HomeDisplayText.NoChange, StringComparison.Ordinal))
            {
                s_logger.LogClipboardConversionSkipped("変換しても内容が変わらない");
                return;
            }

            // 読み取り中に破棄された場合は、結果を破棄してクリップボードに触れない。
            if (_disposed) return;

            try
            {
                _isUpdatingClipboard = true;
                if (_clipboardService.TryWriteText(ConvertedText))
                {
                    s_logger.LogClipboardConverted(text.Length, ConvertedText.Length);
                }
            }
            finally
            {
                _isUpdatingClipboard = false;
            }
        }
        finally
        {
            try
            {
                _clipboardSemaphore.Release();
            }
            catch (ObjectDisposedException)
            {
                // Dispose と競合した場合は解放しない（すべての処理は UI スレッド上で直列に進む）
            }
        }
    }
}
