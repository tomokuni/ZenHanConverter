using EsUtil.ZenHanConverter.App.Core.Enums;
using EsUtil.ZenHanConverter.App.Core.Interfaces;
using EsUtil.ZenHanConverter.App.Core.Logic;
using EsUtil.ZenHanConverter.App.Core.Models;
using EsUtil.ZenHanConverter.App.Core.Presentation.ViewModels;
using System;
using System.Threading.Tasks;
using Xunit;

namespace EsUtil.ZenHanConverter.Tests.App.Core.Presentation.ViewModels;

/// <summary><see cref="HomeViewModel"/> の表示用変換とクリップボード連携を検証します。</summary>
/// <remarks>ホーム画面の ViewModel は 4 つの UI で共有するため、本テストが全 UI の挙動を代表します。</remarks>
public sealed class HomeViewModelTests : IDisposable
{
    /// <summary>変換結果が元テキストと同一の場合に表示される文言。</summary>
    private const string NoChangeText = "変換不要 (変更なし)";

    /// <summary>共有する変換設定。</summary>
    private readonly ConvertConfig _config = TestHelper.CreateDefaultConfig();

    /// <summary>検証対象の変換器。</summary>
    private readonly CharConverter _converter;

    /// <summary>クリップボードのスタブ。</summary>
    private readonly StubClipboardService _clipboard = new();

    /// <summary>検証対象の ViewModel。</summary>
    private readonly HomeViewModel _viewModel;

    /// <summary>テスト クラスの新しいインスタンスを初期化します。</summary>
    public HomeViewModelTests()
    {
        _converter = new CharConverter(_config);
        _viewModel = new HomeViewModel(
            _converter, _clipboard, new AppSetting { IsClipboardConvertEnabled = true }, new ImmediateUiDispatcher());
    }

    /// <summary>テストで生成したインスタンスを破棄します。</summary>
    public void Dispose()
    {
        _viewModel.Dispose();
        _converter.Dispose();
        GC.SuppressFinalize(this);
    }

    [Fact]
    internal void BeforeText_変更時は変換後テキストを更新しクリップボードへ書き戻さない()
    {
        _config.ConvertModeAlphabet = ZenHanMode.ToHan;

        _viewModel.BeforeText = "ＡＢＣ";

        Assert.Equal("ABC", _viewModel.ConvertedText);
        Assert.Null(_clipboard.SetTextArg);
    }

    [Fact]
    internal void BeforeText_変化がない場合は変換不要を表示する()
    {
        _config.ConvertModeAlphabet = ZenHanMode.None;

        _viewModel.BeforeText = "ABC";

        Assert.Equal(NoChangeText, _viewModel.ConvertedText);
    }

    [Fact]
    internal void BeforeText_空文字の場合は空文字を表示する()
    {
        _viewModel.BeforeText = "";

        Assert.Equal(string.Empty, _viewModel.ConvertedText);
    }

    [Theory]
    [InlineData(ConvertConfig.BuiltInPresetAccountingPower, "２０２４年１２月３１日（金）", "2024年12月31日(金)")]
    [InlineData(ConvertConfig.BuiltInPresetAccountingPower, "（株）ＡＢＣ商事 １，２３４，５６７円", "(株)ABC商事 1,234,567円")]
    [InlineData(ConvertConfig.BuiltInPresetAlphanumericHanKanaZen, "ＴＥＬ：０３−１２３４−５６７８（代表）", "TEL:03-1234-5678(代表)")]
    [InlineData(ConvertConfig.BuiltInPresetAlphanumericHanKanaZen, "ﾀﾞｲｽｷﾅﾗｰﾒﾝ! ﾏｲｳｪｲ!", "ダイスキナラーメン! マイウェイ!")]
    internal void BeforeText_組み込みプリセットの変換結果がcoreと一致する(string presetName, string input, string expected)
    {
        // 画面側の経路（BeforeText 変更 → 自動変換）でも、共有 Core と同じ変換結果になることを確認します。
        _config.LoadPreset(presetName);

        _viewModel.BeforeText = input;

        Assert.Equal(expected, _viewModel.ConvertedText);
    }

    [Fact]
    internal void Clipboard_変換が有効な場合は変換して書き戻す()
    {
        _config.ConvertModeAlphabet = ZenHanMode.ToHan;
        _clipboard.Text = "ＡＢＣ";

        _clipboard.RaiseContentChanged();

        Assert.Equal("ABC", _clipboard.SetTextArg);
        Assert.Equal(1, _clipboard.SetTextCount);
        Assert.Equal(1, _clipboard.FlushCount);
    }

    [Fact]
    internal async Task Clipboard_変換が無効な場合は読み書きしない()
    {
        var clipboard = new StubClipboardService { Text = "ＡＢＣ" };
        _config.ConvertModeAlphabet = ZenHanMode.ToHan;

        using var viewModel = new HomeViewModel(
            _converter, clipboard,
            new AppSetting { IsClipboardConvertEnabled = false }, new ImmediateUiDispatcher());

        clipboard.RaiseContentChanged();
        await Task.Delay(50, TestContext.Current.CancellationToken);

        Assert.Equal(0, clipboard.GetTextCount);
        Assert.Equal(0, clipboard.SetTextCount);
        Assert.Equal(string.Empty, viewModel.BeforeText);
        Assert.Equal(string.Empty, viewModel.ConvertedText);
    }

    [Fact]
    internal void Clipboard_変化しない場合は書き戻さない()
    {
        _config.ConvertModeAlphabet = ZenHanMode.None;
        _clipboard.Text = "ABC";

        _clipboard.RaiseContentChanged();

        Assert.Equal(0, _clipboard.SetTextCount);
        Assert.Equal(0, _clipboard.FlushCount);
    }

    [Fact]
    internal void Clipboard_変換後テキストと同一の内容は書き戻さない()
    {
        _config.ConvertModeAlphabet = ZenHanMode.ToHan;
        _viewModel.ConvertedText = "123";
        _clipboard.Text = "123";

        _clipboard.RaiseContentChanged();

        Assert.Equal(0, _clipboard.SetTextCount);
        Assert.Equal(string.Empty, _viewModel.BeforeText);
    }

    [Fact]
    internal void Clipboard_空のテキストは処理しない()
    {
        _clipboard.Text = null;

        _clipboard.RaiseContentChanged();

        Assert.Equal(0, _clipboard.SetTextCount);
    }

    [Fact]
    internal void Clipboard_変換前テキストはクリップボードの内容になる()
    {
        _config.ConvertModeAlphabet = ZenHanMode.ToHan;
        _clipboard.Text = "ＡＢＣ";

        _clipboard.RaiseContentChanged();

        Assert.Equal("ＡＢＣ", _viewModel.BeforeText);
    }

    [Fact]
    internal void 全角半角変換はIsZenHanEnabledに依らず常に有効()
    {
        // 変換の実行可否を切り替える UI はありません（IsZenHanEnabled は画面側で参照しません）。
        _config.IsZenHanEnabled = false;
        _config.ConvertModeAlphabet = ZenHanMode.ToHan;
        _clipboard.Text = "ＡＢＣ";

        _clipboard.RaiseContentChanged();

        Assert.Equal("ABC", _clipboard.SetTextArg);
    }

    [Fact]
    internal void Dispose_イベント購読を解除する()
    {
        _viewModel.Dispose();
        _clipboard.Text = "ＡＢＣ";

        _clipboard.RaiseContentChanged();

        Assert.Equal(0, _clipboard.GetTextCount);
    }

    [Fact]
    internal void Dispose_複数回呼び出しても例外を送出しない()
    {
        _viewModel.Dispose();

        var ex = Record.Exception(_viewModel.Dispose);

        Assert.Null(ex);
    }
    /// <summary>テスト用のクリップボードサービス スタブ。</summary>
    private sealed class StubClipboardService : IClipboardService
    {
        /// <summary>取得対象のテキスト。</summary>
        public string? Text { get; set; }

        /// <summary>最後に設定されたテキスト。</summary>
        public string? SetTextArg { get; private set; }

        /// <summary>SetText の呼び出し回数。</summary>
        public int SetTextCount { get; private set; }

        /// <summary>GetTextAsync の呼び出し回数。</summary>
        public int GetTextCount { get; private set; }

        /// <summary>Flush の呼び出し回数。</summary>
        public int FlushCount { get; private set; }

        /// <summary>クリップボード内容変更イベント。</summary>
        public event EventHandler<EventArgs>? ContentChanged;

        /// <summary>クリップボードからテキストを取得します。</summary>
        /// <returns>設定されたテキスト。</returns>
        public Task<string?> GetTextAsync()
        {
            GetTextCount++;
            return Task.FromResult(Text);
        }

        /// <summary>テキストをクリップボードへ設定します。</summary>
        /// <param name="text">設定するテキスト。</param>
        public void SetText(string text)
        {
            SetTextCount++;
            SetTextArg = text;
        }

        /// <summary>クリップボードをフラッシュします。</summary>
        public void Flush() => FlushCount++;

        /// <summary>リソースを解放します。</summary>
        public void Dispose()
        {
        }

        /// <summary>ContentChanged イベントを発行します。</summary>
        internal void RaiseContentChanged() => ContentChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>呼び出し元のスレッドでそのまま実行する UI 委譲先（テスト用）。</summary>
    private sealed class ImmediateUiDispatcher : IUiDispatcher
    {
        /// <inheritdoc/>
        public void Post(Action action) => action();
    }
}
