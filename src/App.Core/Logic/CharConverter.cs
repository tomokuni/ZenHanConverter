using EsUtil.ZenHanConverter.App.Core.Interfaces;
using EsUtil.ZenHanConverter.App.Core.Models;
using EsUtil.Feature.ZenHan;
using System;
using System.ComponentModel;
using System.Linq;

namespace EsUtil.ZenHanConverter.App.Core.Logic;

/// <summary>ConvertConfig の設定に基づいて文字列の全角/半角変換を実行します。</summary>
/// <remarks>
/// 変換の本体（変換ペアの組み立て・正規化・連続スペースの整形・置換ルールの適用）は
/// EsUtil.Feature.ZenHan.Core の <see cref="ZenHanConversionEngine"/> が行います。<br/>
/// 本クラスは <see cref="ConvertConfig"/> のモード設定を <see cref="ZenHanConversionOptions"/> へ写し、変換を委譲します。<br/><br/>
/// 特徴: <br/>
/// - Config が変更されたときに変換エンジンを破棄し、次の変換で変換ペアを作り直します。<br/>
/// - 変換の実行可否（<see cref="ConvertConfig.IsZenHanEnabled"/>）は参照しません（呼び出し側のポリシーです）。<br/><br/>
/// 注意点: <br/>
/// - 変換は文字単位のペアテーブル置換に基づきます。<br/>
/// - ユーザー定義の不正な正規表現は無視して処理を続けます。
/// </remarks>
public partial class CharConverter : ITextConverter, IDisposable
{
    /// <summary>変換設定を取得します。</summary>
    /// <value>このコンバーターが使用する ConvertConfig インスタンス。</value>
    public ConvertConfig Config { get; private set; }

    /// <summary>設定から作り直す変換エンジン。Config 変更時に null へ戻します。</summary>
    private ZenHanConversionEngine? _engine;

    /// <summary>Dispose 済みフラグ。</summary>
    private bool _disposed;

    /// <summary>CharConverter の新しいインスタンスを初期化します。</summary>
    /// <param name="config">変換設定。この設定の変更を監視し、変換エンジンを破棄します。</param>
    public CharConverter(ConvertConfig config)
    {
        Config = config;
        Config.PropertyChanged += OnConfigPropertyChanged;
    }

    /// <summary>設定変更時に変換エンジンを破棄します。</summary>
    private void OnConfigPropertyChanged(object? sender, PropertyChangedEventArgs e)
        => _engine = null;

    /// <summary>リソースを解放します。Config.PropertyChanged の購読を解除します。</summary>
    public void Dispose()
    {
        if (_disposed) return;
        Config.PropertyChanged -= OnConfigPropertyChanged;
        _disposed = true;
        GC.SuppressFinalize(this);
    }

    /// <summary>現在の Config に基づく変換ペアを取得します。</summary>
    /// <remarks>結果は変換エンジンが保持し、Config が変更されるまで再利用されます。</remarks>
    /// <returns>現在の設定に基づく変換ペア</returns>
    public ConvertPairs GetConvertPairs() => GetEngine().GetConvertPairs();

    /// <summary>テキスト変換を実行します。</summary>
    /// <remarks>
    /// 処理内容は <see cref="ZenHanConversionEngine.Convert"/> に委譲します。<br/>
    /// 空文字と null はそのまま返します。
    /// </remarks>
    /// <param name="text">変換対象のテキスト。null の場合は null を返す。</param>
    /// <returns>変換結果のテキスト</returns>
    public string Convert(string text)
    {
        if (string.IsNullOrEmpty(text))
            return text;

        return GetEngine().Convert(text);
    }

    /// <summary>現在の Config に対応する変換エンジンを取得します。</summary>
    /// <returns>変換エンジン。未生成の場合は現在の設定から生成する。</returns>
    private ZenHanConversionEngine GetEngine()
        => _engine ??= new ZenHanConversionEngine(CreateOptions());

    /// <summary>ConvertConfig の設定を変換エンジンの設定へ写します。</summary>
    /// <returns>現在の Config の内容を反映した変換エンジンの設定。</returns>
    private ZenHanConversionOptions CreateOptions() => new()
    {
        NumberMode = Config.ConvertModeNumber,
        AlphabetMode = Config.ConvertModeAlphabet,
        SymbolParenthesisMode = Config.ConvertModeSymbolParenthesis,
        SymbolSquareBracketMode = Config.ConvertModeSymbolSquareBracket,
        SymbolCurlyBracketMode = Config.ConvertModeSymbolCurlyBracket,
        SymbolDoubleQuoteMode = Config.ConvertModeSymbolDoubleQuote,
        SymbolSingleQuoteMode = Config.ConvertModeSymbolSingleQuote,
        SymbolCommaMode = Config.ConvertModeSymbolComma,
        SymbolPeriodMode = Config.ConvertModeSymbolPeriod,
        SymbolColonMode = Config.ConvertModeSymbolColon,
        SymbolSemicolonMode = Config.ConvertModeSymbolSemicolon,
        SymbolLessThanMode = Config.ConvertModeSymbolLessThan,
        SymbolEqualMode = Config.ConvertModeSymbolEqual,
        SymbolGreaterThanMode = Config.ConvertModeSymbolGreaterThan,
        SymbolPlusMode = Config.ConvertModeSymbolPlus,
        SymbolHyphenMinusMode = Config.ConvertModeSymbolHyphenMinus,
        SymbolExclamationMode = Config.ConvertModeSymbolExclamation,
        SymbolSharpMode = Config.ConvertModeSymbolSharp,
        SymbolDollarMode = Config.ConvertModeSymbolDollar,
        SymbolPercentMode = Config.ConvertModeSymbolPercent,
        SymbolAmpersandMode = Config.ConvertModeSymbolAmpersand,
        SymbolAsteriskMode = Config.ConvertModeSymbolAsterisk,
        SymbolSlashMode = Config.ConvertModeSymbolSlash,
        SymbolQuestionMode = Config.ConvertModeSymbolQuestion,
        SymbolAtMode = Config.ConvertModeSymbolAt,
        SymbolCaretMode = Config.ConvertModeSymbolCaret,
        SymbolUnderBarMode = Config.ConvertModeSymbolUnderBar,
        SymbolBackquoteMode = Config.ConvertModeSymbolBackquote,
        SymbolVerticalBarMode = Config.ConvertModeSymbolVerticalBar,
        SymbolTildeMode = Config.ConvertModeSymbolTilde,
        SymbolSpaceMode = Config.ConvertModeSymbolSpace,
        KanaHanMode = Config.ConvertModeKanaHan,
        KanaZenKatakanaMode = Config.ConvertModeKanaZenKata,
        KanaZenHiraganaMode = Config.ConvertModeKanaZenHira,
        KanaVoiceMode = Config.ConvertModeEtcKanaVoice,
        KanaSemiVoiceMode = Config.ConvertModeEtcKanaSemiVoice,
        KanaMiddleDotMode = Config.ConvertModeEtcKanaMiddleDot,
        KanaLeftCornerBracketMode = Config.ConvertModeEtcKanaLeftCornerBracket,
        KanaRightCornerBracketMode = Config.ConvertModeEtcKanaRightCornerBracket,
        KanaProlongMode = Config.ConvertModeEtcKanaProlong,
        KanaPeriodMode = Config.ConvertModeEtcKanaPeriod,
        KanaCommaMode = Config.ConvertModeEtcKanaComma,
        BackslashHanMode = Config.ConvertModeEtcBackslashHan,
        BackslashZenMode = Config.ConvertModeEtcBackslashZen,
        YenHanMode = Config.ConvertModeEtcYenHan,
        YenZenMode = Config.ConvertModeEtcYenZen,
        TabSpaceMode = Config.ConvertModeEtcTabSpace,
        NewlineMode = Config.ConvertModeEtcNewline,
        MultiSpaceMode = Config.ConvertModeEtcMultiSpace,
        ReplacementRules = [.. Config.ReplacePairs.Select(pair => new ZenHanReplacementRule(pair.Search, pair.Replace, pair.IsRegex))],
        RegexMatchTimeout = RegexSettings.MatchTimeout,
    };
}