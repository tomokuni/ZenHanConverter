namespace EsUtil.ZenHanConverter.App.Core.Presentation.Helpers;

/// <summary>セグメント行のラベルを名称部と記号部へ分ける純粋ロジックを提供します。</summary>
public static class SegmentLabelLayout
{
    /// <summary>項目ラベルを名称部と記号部へ分割する区切り文字。</summary>
    private const char LabelSeparator = '\u3000';

    /// <summary>項目ラベルを名称部と記号部へ分割します。</summary>
    /// <param name="label">項目ラベル（"名称　記号" 形式。記号がないラベルも許容）。</param>
    /// <returns>名称部と記号部（記号がない場合は記号部が空文字）。</returns>
    /// <remarks>区切りは最後の全角スペースとし、名称に含まれる空白は名称部へ残します。</remarks>
    public static (string Name, string Symbol) Split(string label)
    {
        var index = label.LastIndexOf(LabelSeparator, System.StringComparison.Ordinal);
        return index < 0 ? (label, string.Empty) : (label[..index], label[(index + 1)..]);
    }
}
