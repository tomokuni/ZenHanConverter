using EsUtil.ZenHanConverter.App.Core.Presentation.Helpers;
using Xunit;

namespace EsUtil.ZenHanConverter.Tests.App.Core.Presentation.Helpers;

/// <summary><see cref="SplitLayout"/> の分割比率の計算と補正を検証します。</summary>
/// <remarks>4 つの UI で共通に使用するため、上下限や境界条件をここで固定します。</remarks>
public sealed class SplitLayoutTests
{
    private const double TrackHeight = 400;

    [Fact]
    internal void DefaultRatio_は上下を等分する()
    {
        Assert.Equal(0.5, SplitLayout.DefaultRatio);
    }

    [Theory]
    [InlineData(0.0, SplitLayout.MinRatio)]
    [InlineData(-1.0, SplitLayout.MinRatio)]
    [InlineData(0.1, 0.1)]
    [InlineData(0.5, 0.5)]
    [InlineData(0.9, 0.9)]
    [InlineData(1.0, SplitLayout.MaxRatio)]
    [InlineData(2.0, SplitLayout.MaxRatio)]
    internal void ClampRatio_は上下限の範囲へ補正する(double input, double expected)
    {
        Assert.Equal(expected, SplitLayout.ClampRatio(input));
    }

    [Fact]
    internal void ClampRatio_非数は既定値へ補正する()
    {
        Assert.Equal(SplitLayout.DefaultRatio, SplitLayout.ClampRatio(double.NaN));
    }

    [Theory]
    [InlineData(SplitLayout.MinRatio)]
    [InlineData(0.5)]
    [InlineData(SplitLayout.MaxRatio)]
    internal void TopWeightとBottomWeight_の合計は1になる(double ratio)
    {
        var total = SplitLayout.TopWeight(ratio) + SplitLayout.BottomWeight(ratio);
        Assert.Equal(1.0, total, 10);
    }

    [Fact]
    internal void RatioFromDrag_下方向の移動は比率を増やす()
    {
        Assert.Equal(0.75, SplitLayout.RatioFromDrag(0.5, 100, TrackHeight), 10);
    }

    [Fact]
    internal void RatioFromDrag_上方向の移動は比率を減らす()
    {
        Assert.Equal(0.25, SplitLayout.RatioFromDrag(0.5, -100, TrackHeight), 10);
    }

    [Fact]
    internal void RatioFromDrag_移動量が0の場合は開始比率を返す()
    {
        Assert.Equal(0.5, SplitLayout.RatioFromDrag(0.5, 0, TrackHeight));
    }

    [Fact]
    internal void RatioFromDrag_下限を下回る移動は下限で止まる()
    {
        Assert.Equal(SplitLayout.MinRatio, SplitLayout.RatioFromDrag(0.5, -TrackHeight, TrackHeight), 10);
    }

    [Fact]
    internal void RatioFromDrag_上限を上回る移動は上限で止まる()
    {
        Assert.Equal(SplitLayout.MaxRatio, SplitLayout.RatioFromDrag(0.5, TrackHeight, TrackHeight), 10);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    internal void RatioFromDrag_高さが0以下の場合は開始比率を返す(double trackHeight)
    {
        Assert.Equal(0.5, SplitLayout.RatioFromDrag(0.5, 50, trackHeight));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    internal void RatioFromDrag_移動量が非数の場合は開始比率を返す(double deltaY)
    {
        Assert.Equal(0.5, SplitLayout.RatioFromDrag(0.5, deltaY, TrackHeight));
    }

    [Fact]
    internal void RatioFromDrag_開始比率が上限を超える場合は補正する()
    {
        Assert.Equal(SplitLayout.MaxRatio, SplitLayout.RatioFromDrag(1.0, TrackHeight, TrackHeight), 10);
    }
}
