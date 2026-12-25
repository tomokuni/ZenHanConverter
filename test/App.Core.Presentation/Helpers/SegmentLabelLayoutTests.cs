using EsUtil.ZenHanConverter.App.Core.Presentation.Helpers;
using Xunit;

namespace EsUtil.ZenHanConverter.Tests.App.Core.Presentation.Helpers;

/// <summary><see cref="SegmentLabelLayout"/> のラベル分割を検証します。</summary>
public sealed class SegmentLabelLayoutTests
{
    [Fact]
    internal void Splitは名称と記号へ分割する()
    {
        var (name, symbol) = SegmentLabelLayout.Split("丸括弧　（）");

        Assert.Equal("丸括弧", name);
        Assert.Equal("（）", symbol);
    }

    [Fact]
    internal void Splitは区切りが無いラベルを名称へ残す()
    {
        var (name, symbol) = SegmentLabelLayout.Split("数字 の変換");

        Assert.Equal("数字 の変換", name);
        Assert.Equal(string.Empty, symbol);
    }
}
