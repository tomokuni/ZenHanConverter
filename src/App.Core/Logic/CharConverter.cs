using EsUtil.ZenHanConverter.App.Core.Enums;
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
        NumberMode = ToConversionMode(Config.ConvertModeNumber),
        AlphabetMode = ToConversionMode(Config.ConvertModeAlphabet),
        SymbolParenthesisMode = ToConversionMode(Config.ConvertModeSymbolParenthesis),
        SymbolSquareBracketMode = ToConversionMode(Config.ConvertModeSymbolSquareBracket),
        SymbolCurlyBracketMode = ToConversionMode(Config.ConvertModeSymbolCurlyBracket),
        SymbolDoubleQuoteMode = ToConversionMode(Config.ConvertModeSymbolDoubleQuote),
        SymbolSingleQuoteMode = ToConversionMode(Config.ConvertModeSymbolSingleQuote),
        SymbolCommaMode = ToConversionMode(Config.ConvertModeSymbolComma),
        SymbolPeriodMode = ToConversionMode(Config.ConvertModeSymbolPeriod),
        SymbolColonMode = ToConversionMode(Config.ConvertModeSymbolColon),
        SymbolSemicolonMode = ToConversionMode(Config.ConvertModeSymbolSemicolon),
        SymbolLessThanMode = ToConversionMode(Config.ConvertModeSymbolLessThan),
        SymbolEqualMode = ToConversionMode(Config.ConvertModeSymbolEqual),
        SymbolGreaterThanMode = ToConversionMode(Config.ConvertModeSymbolGreaterThan),
        SymbolPlusMode = ToConversionMode(Config.ConvertModeSymbolPlus),
        SymbolHyphenMinusMode = ToConversionMode(Config.ConvertModeSymbolHyphenMinus),
        SymbolExclamationMode = ToConversionMode(Config.ConvertModeSymbolExclamation),
        SymbolSharpMode = ToConversionMode(Config.ConvertModeSymbolSharp),
        SymbolDollarMode = ToConversionMode(Config.ConvertModeSymbolDollar),
        SymbolPercentMode = ToConversionMode(Config.ConvertModeSymbolPercent),
        SymbolAmpersandMode = ToConversionMode(Config.ConvertModeSymbolAmpersand),
        SymbolAsteriskMode = ToConversionMode(Config.ConvertModeSymbolAsterisk),
        SymbolSlashMode = ToConversionMode(Config.ConvertModeSymbolSlash),
        SymbolQuestionMode = ToConversionMode(Config.ConvertModeSymbolQuestion),
        SymbolAtMode = ToConversionMode(Config.ConvertModeSymbolAt),
        SymbolCaretMode = ToConversionMode(Config.ConvertModeSymbolCaret),
        SymbolUnderBarMode = ToConversionMode(Config.ConvertModeSymbolUnderBar),
        SymbolBackquoteMode = ToConversionMode(Config.ConvertModeSymbolBackquote),
        SymbolVerticalBarMode = ToConversionMode(Config.ConvertModeSymbolVerticalBar),
        SymbolTildeMode = ToConversionMode(Config.ConvertModeSymbolTilde),
        SymbolSpaceMode = ToConversionMode(Config.ConvertModeSymbolSpace),
        KanaHanMode = ToKanaConversionMode(Config.ConvertModeKanaHan),
        KanaZenKatakanaMode = ToKanaConversionMode(Config.ConvertModeKanaZenKata),
        KanaZenHiraganaMode = ToKanaConversionMode(Config.ConvertModeKanaZenHira),
        KanaVoiceMode = ToConversionMode(Config.ConvertModeEtcKanaVoice),
        KanaSemiVoiceMode = ToConversionMode(Config.ConvertModeEtcKanaSemiVoice),
        KanaMiddleDotMode = ToConversionMode(Config.ConvertModeEtcKanaMiddleDot),
        KanaLeftCornerBracketMode = ToConversionMode(Config.ConvertModeEtcKanaLeftCornerBracket),
        KanaRightCornerBracketMode = ToConversionMode(Config.ConvertModeEtcKanaRightCornerBracket),
        KanaProlongMode = ToPunctuationMode(Config.ConvertModeEtcKanaProlong),
        KanaPeriodMode = ToPunctuationMode(Config.ConvertModeEtcKanaPeriod),
        KanaCommaMode = ToPunctuationMode(Config.ConvertModeEtcKanaComma),
        BackslashHanMode = ToYenConversionMode(Config.ConvertModeEtcBackslashHan),
        BackslashZenMode = ToYenConversionMode(Config.ConvertModeEtcBackslashZen),
        YenHanMode = ToYenConversionMode(Config.ConvertModeEtcYenHan),
        YenZenMode = ToYenConversionMode(Config.ConvertModeEtcYenZen),
        TabSpaceMode = ToSpecialConversionMode(Config.ConvertModeEtcTabSpace),
        NewlineMode = ToSpecialConversionMode(Config.ConvertModeEtcNewline),
        MultiSpaceMode = ToSpecialConversionMode(Config.ConvertModeEtcMultiSpace),
        ReplacementRules = [.. Config.ReplacePairs.Select(pair => new ZenHanReplacementRule(pair.Search, pair.Replace, pair.IsRegex))],
        RegexMatchTimeout = RegexSettings.MatchTimeout,
    };

    /// <summary>アプリの全角・半角モードを変換エンジンのモードへ変換します。</summary>
    /// <param name="mode">アプリの変換モード。</param>
    /// <returns>変換エンジンの変換方向。</returns>
    private static ZenHanConversionMode ToConversionMode(ZenHanMode mode) => mode switch
    {
        ZenHanMode.ToHan => ZenHanConversionMode.ToHan,
        ZenHanMode.ToZen => ZenHanConversionMode.ToZen,
        _ => ZenHanConversionMode.None,
    };

    /// <summary>アプリのかな変換モードを変換エンジンのモードへ変換します。</summary>
    /// <param name="mode">アプリのかな変換モード。</param>
    /// <returns>変換エンジンのかな変換方向。</returns>
    private static ZenHanKanaConversionMode ToKanaConversionMode(ZenHanKanaMode mode) => mode switch
    {
        ZenHanKanaMode.ToHan => ZenHanKanaConversionMode.ToHan,
        ZenHanKanaMode.ToZenKata => ZenHanKanaConversionMode.ToZenKatakana,
        ZenHanKanaMode.ToZenHira => ZenHanKanaConversionMode.ToZenHiragana,
        _ => ZenHanKanaConversionMode.None,
    };

    /// <summary>アプリのかな約物モードを変換エンジンのモードへ変換します。</summary>
    /// <param name="mode">アプリのかな約物の変換モード。</param>
    /// <returns>変換エンジンのかな約物の変換方向。</returns>
    private static ZenHanPunctuationMode ToPunctuationMode(ZenHanEtcZenHanAsciiMode mode) => mode switch
    {
        ZenHanEtcZenHanAsciiMode.ToHan => ZenHanPunctuationMode.ToHan,
        ZenHanEtcZenHanAsciiMode.ToZen => ZenHanPunctuationMode.ToZen,
        ZenHanEtcZenHanAsciiMode.ToAscii => ZenHanPunctuationMode.ToAscii,
        _ => ZenHanPunctuationMode.None,
    };

    /// <summary>アプリのバックスラッシュ・円記号モードを変換エンジンのモードへ変換します。</summary>
    /// <param name="mode">アプリのバックスラッシュ・円記号の変換モード。</param>
    /// <returns>変換エンジンの変換先。</returns>
    private static ZenHanYenConversionMode ToYenConversionMode(ZenHanEtcYenMode mode) => mode switch
    {
        ZenHanEtcYenMode.ToHanBackslash => ZenHanYenConversionMode.ToHanBackslash,
        ZenHanEtcYenMode.ToZenBackslash => ZenHanYenConversionMode.ToZenBackslash,
        ZenHanEtcYenMode.ToHanYen => ZenHanYenConversionMode.ToHanYen,
        ZenHanEtcYenMode.ToZenYen => ZenHanYenConversionMode.ToZenYen,
        _ => ZenHanYenConversionMode.None,
    };

    /// <summary>アプリの特殊文字モードを変換エンジンのモードへ変換します。</summary>
    /// <param name="mode">アプリの特殊文字の変換モード。</param>
    /// <returns>変換エンジンの特殊文字の変換方向。</returns>
    private static ZenHanSpecialConversionMode ToSpecialConversionMode(ZenHanEtcSpecial mode) => mode switch
    {
        ZenHanEtcSpecial.Remove => ZenHanSpecialConversionMode.Remove,
        ZenHanEtcSpecial.ToHanSpace => ZenHanSpecialConversionMode.ToHanSpace,
        ZenHanEtcSpecial.ToZenSpace => ZenHanSpecialConversionMode.ToZenSpace,
        _ => ZenHanSpecialConversionMode.None,
    };
}